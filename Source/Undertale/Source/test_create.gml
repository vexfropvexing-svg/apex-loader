part = environment_get_variable("APEX_PART");
logname = "log_" + part + ".txt";
if (file_exists(logname)) { file_delete(logname); }
stage = 0;
t = 0;
n = 0;
good = 0;
seen = 0;
audio_master_gain(0);
window_set_position(-3000, 100);
shot = "";
pz = 0;
pr = 0;
