// Keys pressed only inside this game
if (pz == 1 && global.ax_open == 0)
{
    global.control_pressed[0] = 1;
    global.control_state[0] = 1;
}
if (pr == 1 && instance_exists(obj_time))
{
    obj_time.right = 1;
}
