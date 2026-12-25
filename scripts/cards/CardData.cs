using Godot;

// Runtime cards live in C# hands, piles and undo lists. Their identities must
// stay distinct even for two copies of the same plant. Only the definition
// and artwork are shared Godot resources, so draws need no native allocation.
public sealed class CardData
{
	public PlantDefinition PlantDefinition { get; }
	public string CardName => PlantDefinition.DisplayName;
	public Texture2D CardImage => PlantDefinition.CardImage;
	public CardType CardType => CardType.Plant;
	public PlantType PlantType => PlantDefinition.Type;

	private CardData(PlantDefinition definition) => PlantDefinition = definition;

	public static CardData CreatePlantCard(PlantType plantType)
	{
		var definition = PlantDatabase.Get(plantType);
		if (definition != null)
			return new CardData(definition);

		GD.PushError($"CardData: Plant definition is missing for {plantType}.");
		return null;
	}
}
