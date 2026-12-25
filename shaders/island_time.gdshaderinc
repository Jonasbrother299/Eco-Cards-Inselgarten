// The garden can hold the wind and the current for a photograph.
// Menus, matches and the mill year always use Godot's normal clock.
global uniform float garden_clock;
#define ISLAND_TIME (garden_clock >= 0.0 ? garden_clock : TIME)
