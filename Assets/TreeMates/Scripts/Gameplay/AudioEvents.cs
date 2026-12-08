namespace TreeMates
{
    internal static class AudioEvents
    {
        internal const string A_day_amb = "event:/Ambience/A_day_amb";
        internal const string A_market_amb = "event:/Ambience/A_market_amb";
        internal const string A_night_amb = "event:/Ambience/A_night_amb";
        internal const string M1_Menu = "event:/Music/M1_Menu";
        internal const string M2_Shop = "event:/Music/M2_Shop";
        internal const string M3_Outdoor = "event:/Music/M3_Outdoor";
        internal const string M4_Night = "event:/Music/M4_Night";
        internal const string M5_Greenhouse = "event:/Music/M5_Greenhouse";
        internal const string M6_Challenge = "event:/Music/M6_Challenge";
        internal const string Layer_Tension = "event:/Music/Layer_Tension";
        internal const string Layer_Joy = "event:/Music/Layer_Joy";
        internal const string S_bloom = "event:/SFX/S_bloom";
        internal const string S_coin = "event:/SFX/S_coin";
        internal const string S_deselect = "event:/SFX/S_deselect";
        internal const string S_hover = "event:/SFX/S_hover";
        internal const string S_drop = "event:/SFX/S_drop";
        internal const string S_extra_moves = "event:/SFX/S_extra_moves";
        internal const string S_hint = "event:/SFX/S_hint";
        internal const string S_lamp_on = "event:/SFX/S_lamp_on";
        internal const string S_lose = "event:/SFX/S_lose";
        internal const string S_move_low = "event:/SFX/S_move_low";
        internal const string S_pick = "event:/SFX/S_pick";
        internal const string S_rain_loop = "event:/SFX/S_rain_loop";
        internal const string S_rain_stop = "event:/SFX/S_rain_stop";
        internal const string S_return = "event:/SFX/S_return";
        internal const string S_reward = "event:/SFX/S_reward";
        internal const string S_soil_wet = "event:/SFX/S_soil_wet";
        internal const string S_spray = "event:/SFX/S_spray";
        internal const string S_star1 = "event:/SFX/S_star1";
        internal const string S_star2 = "event:/SFX/S_star2";
        internal const string S_star3 = "event:/SFX/S_star3";
        internal const string S_swap = "event:/SFX/S_swap";
        internal const string S_umbrella = "event:/SFX/S_umbrella";
        internal const string S_wilt = "event:/SFX/S_wilt";
        internal const string S_win = "event:/SFX/S_win";
        internal const string U_back = "event:/UI/U_back";
        internal const string U_locked = "event:/UI/U_locked";
        internal const string U_npc_talk = "event:/UI/U_npc_talk";
        internal const string U_page = "event:/UI/U_page";
        internal const string U_popup_close = "event:/UI/U_popup_close";
        internal const string U_popup_open = "event:/UI/U_popup_open";
        internal const string U_scroll = "event:/UI/U_scroll";
        internal const string U_slider = "event:/UI/U_slider";
        internal const string U_splash = "event:/UI/U_splash";
        internal const string U_tap = "event:/UI/U_tap";
        internal const string U_toggle = "event:/UI/U_toggle";
        internal const string U_transition = "event:/UI/U_transition";
        internal const string U_unlock = "event:/UI/U_unlock";
        internal const string V_Cry = "event:/Voice/V_Cry";
        internal const string V_Happy = "event:/Voice/V_Happy";
        internal const string V_Pick = "event:/Voice/V_Pick";
        internal const string V_Sad = "event:/Voice/V_Sad";
        internal const string V_Think = "event:/Voice/V_Think";
        internal const string V_Win = "event:/Voice/V_Win";
        internal const string Pause = "snapshot:/Pause";
        internal const string Popup = "snapshot:/Popup";
        internal const string Result = "snapshot:/Result";
        internal const string Intro = "snapshot:/Intro";

        internal static readonly string[] Stars = { S_star1, S_star2, S_star3 };

        internal static string Music(LevelDefinition level)
        {
            if (level == null)
            {
                return M1_Menu;
            }
            if (level.kind == LevelKind.Challenge || level.levelIndex == 20)
            {
                return M6_Challenge;
            }
            if (level.IsNight)
            {
                return M4_Night;
            }
            if (level.chapterIndex == 1)
            {
                return M2_Shop;
            }
            return level.chapterIndex == 5 ? M5_Greenhouse : M3_Outdoor;
        }
    }
}
