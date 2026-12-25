using Godot;

// On llvmpipe the interpolated attributes of some sub-pixel triangles
// become non-finite. Depth of field spreads a single bad pixel across the
// portrait, and glow turns it into a white flash. Check the HDR buffer
// before either pass, only for this software rasterizer.
internal partial class PortraitPixels : CompositorEffect
{
	private Rid _shader;
	private Rid _pipeline;
	private bool _attempted, _detached;
	private readonly Godot.Collections.Array<CompositorEffect> _effects = new();
	private readonly RDUniform _image = new() { UniformType = RenderingDevice.UniformType.Image };
	private readonly Godot.Collections.Array<RDUniform> _inputs = new();

	internal static PortraitPixels Attach(Camera3D camera)
	{
		if (DisplayServer.GetName() == "headless" ||
			!RenderingServer.GetVideoAdapterName().Contains("llvmpipe", System.StringComparison.OrdinalIgnoreCase))
			return null;

		var check = new PortraitPixels { EffectCallbackType = EffectCallbackTypeEnum.PostTransparent, AccessResolvedColor = true };
		check._effects.Add(check);
		camera.Compositor = new Compositor { CompositorEffects = check._effects };
		return check;
	}

	private const string Source = """
		#version 450
		layout(local_size_x = 8, local_size_y = 8) in;
		layout(rgba16f, set = 0, binding = 0) uniform image2D scene;

		void main() {
			// One writer per quad. No neighbour can read a sample being replaced.
			ivec2 size = imageSize(scene);
			ivec2 base = ivec2(gl_GlobalInvocationID.xy) * 2;
			if (any(greaterThanEqual(base, size))) return;
			vec4 sum = vec4(0.0);
			int valid = 0, mask = 0;
			for (int i = 0; i < 4; i++) {
				ivec2 pixel = base + ivec2(i & 1, i >> 1);
				if (any(greaterThanEqual(pixel, size))) continue;
				vec4 c = imageLoad(scene, pixel);
				if (any(isinf(c)) || any(isnan(c))) {
					mask |= 1 << i;
				} else {
					sum += c;
					valid++;
				}
			}
			if (mask == 0) return;
			vec4 replacement = valid == 0 ? vec4(0.06, 0.07, 0.04, 1.0) : sum / float(valid);
			for (int i = 0; i < 4; i++) {
				if ((mask & (1 << i)) != 0)
					imageStore(scene, base + ivec2(i & 1, i >> 1), replacement);
			}
		}
		""";

	public override void _RenderCallback(int effectCallbackType, RenderData renderData)
	{
		if (renderData.GetRenderSceneBuffers() is not RenderSceneBuffersRD buffers) return;
		var device = RenderingServer.GetRenderingDevice();
		if (!_attempted)
		{
			_attempted = true;
			using var source = new RDShaderSource { SourceCompute = Source };
			using var code = device.ShaderCompileSpirVFromSource(source);
			if (!string.IsNullOrEmpty(code.CompileErrorCompute))
			{
				GD.PushWarning(code.CompileErrorCompute);
				return;
			}
			_shader = device.ShaderCreateFromSpirV(code);
			_pipeline = device.ComputePipelineCreate(_shader);
			_inputs.Add(_image);
		}
		if (!_pipeline.IsValid) return;
		var size = buffers.GetInternalSize();
		for (uint view = 0; view < buffers.GetViewCount(); view++)
		{
			_image.ClearIds();
			_image.AddId(buffers.GetColorLayer(view));
			var bindings = UniformSetCacheRD.GetCache(_shader, 0, _inputs);
			long list = device.ComputeListBegin();
			device.ComputeListBindComputePipeline(list, _pipeline);
			device.ComputeListBindUniformSet(list, bindings, 0);
			device.ComputeListDispatch(list, (uint)(size.X + 15) / 16, (uint)(size.Y + 15) / 16, 1);
			device.ComputeListEnd();
		}
	}

	internal void Detach(Camera3D camera)
	{
		if (_detached) return;
		_detached = true;
		// This compositor belongs exclusively to this camera. Drop both
		// references before the rendering server shuts down, even if the
		// managed wrappers survive several trips back to the main menu.
		if (IsInstanceValid(camera))
		{
			var compositor = camera.Compositor;
			camera.Compositor = null;
			compositor?.Dispose();
		}
		_effects.Clear();
		RenderingServer.CallOnRenderThread(Callable.From(() =>
		{
			if (_shader.IsValid) RenderingServer.GetRenderingDevice().FreeRid(_shader);
			_inputs.Clear();
			_image.Dispose();
		}));
		Dispose();
	}
}
