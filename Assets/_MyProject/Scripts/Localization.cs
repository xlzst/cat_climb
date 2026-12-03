using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace MyProject
{
    public enum GameLanguage
    {
        English = 0,
        Korean = 1,
        Japanese = 2,
        TraditionalChinese = 3,
        Spanish = 4,
        Portuguese = 5
    }

    /// <summary>
    /// Central 6-language localization table (EN, KR, JA, ZH-TW, ES, PT) and runtime language manager.
    /// Reads persisted choice from SaveData ("en", "ko", "ja", "zh_tw", "es", "pt") and falls back to
    /// Application.systemLanguage on first launch.
    /// </summary>
    public static class Loc
    {
        private struct Entry
        {
            public readonly string en;
            public readonly string ko;

            public Entry(string english, string korean)
            {
                en = english;
                ko = korean;
            }
        }

        public static readonly GameLanguage[] SupportedLanguages =
        {
            GameLanguage.English,
            GameLanguage.Korean,
            GameLanguage.Japanese,
            GameLanguage.TraditionalChinese,
            GameLanguage.Spanish,
            GameLanguage.Portuguese
        };

        public static event Action<GameLanguage> OnLanguageChanged;

        private static bool initialized = false;
        private static GameLanguage currentLanguage = GameLanguage.English;

        public static GameLanguage CurrentLanguage
        {
            get
            {
                EnsureInitialized();
                return currentLanguage;
            }
        }

        public static bool IsKorean => CurrentLanguage == GameLanguage.Korean;
        public static bool UsesCjkFont => CurrentLanguage == GameLanguage.Japanese || CurrentLanguage == GameLanguage.TraditionalChinese;

        public static string GetLanguageCode(GameLanguage lang)
        {
            return lang switch
            {
                GameLanguage.Korean => "ko",
                GameLanguage.Japanese => "ja",
                GameLanguage.TraditionalChinese => "zh_tw",
                GameLanguage.Spanish => "es",
                GameLanguage.Portuguese => "pt",
                _ => "en"
            };
        }

        public static string GetNativeLanguageName(GameLanguage lang)
        {
            return lang switch
            {
                GameLanguage.Korean => "한국어",
                GameLanguage.Japanese => "日本語",
                GameLanguage.TraditionalChinese => "繁體中文",
                GameLanguage.Spanish => "ESPAÑOL",
                GameLanguage.Portuguese => "PORTUGUÊS",
                _ => "ENGLISH"
            };
        }

        private static void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;

            string code = SaveData.GetLanguageCode();
            if (code == "ko")
            {
                currentLanguage = GameLanguage.Korean;
            }
            else if (code == "ja" || code == "jp")
            {
                currentLanguage = GameLanguage.Japanese;
            }
            else if (code == "zh_tw" || code == "zh-tw" || code == "zh")
            {
                currentLanguage = GameLanguage.TraditionalChinese;
            }
            else if (code == "es")
            {
                currentLanguage = GameLanguage.Spanish;
            }
            else if (code == "pt" || code == "pt_br" || code == "pt-br")
            {
                currentLanguage = GameLanguage.Portuguese;
            }
            else if (code == "en")
            {
                currentLanguage = GameLanguage.English;
            }
            else
            {
                currentLanguage = Application.systemLanguage switch
                {
                    SystemLanguage.Korean => GameLanguage.Korean,
                    SystemLanguage.Japanese => GameLanguage.Japanese,
                    SystemLanguage.ChineseTraditional => GameLanguage.TraditionalChinese,
                    SystemLanguage.Chinese => GameLanguage.TraditionalChinese,
                    SystemLanguage.Spanish => GameLanguage.Spanish,
                    SystemLanguage.Portuguese => GameLanguage.Portuguese,
                    _ => GameLanguage.English
                };
            }
        }

        public static void ReloadFromSave()
        {
            initialized = false;
            EnsureInitialized();
        }

        public static void SetLanguage(GameLanguage lang)
        {
            initialized = true;
            currentLanguage = lang;
            SaveData.SetLanguageCode(GetLanguageCode(lang));
            OnLanguageChanged?.Invoke(currentLanguage);
        }

        private static string ResolveForLanguage(GameLanguage lang, string key, Entry entry)
        {
            switch (lang)
            {
                case GameLanguage.Korean:
                    return entry.ko;
                case GameLanguage.Japanese:
                    return LocalizationTables.Japanese.TryGetValue(key, out string ja) ? ja : entry.en;
                case GameLanguage.TraditionalChinese:
                    return LocalizationTables.TraditionalChinese.TryGetValue(key, out string zhtw) ? zhtw : entry.en;
                case GameLanguage.Spanish:
                    return LocalizationTables.Spanish.TryGetValue(key, out string es) ? es : entry.en;
                case GameLanguage.Portuguese:
                    return LocalizationTables.Portuguese.TryGetValue(key, out string pt) ? pt : entry.en;
                case GameLanguage.English:
                default:
                    return entry.en;
            }
        }

        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            if (Entries.TryGetValue(key, out Entry e))
            {
                return ResolveForLanguage(CurrentLanguage, key, e);
            }
            return key;
        }

        public static string GetOrFallback(string key, string fallback)
        {
            if (!string.IsNullOrEmpty(key) && Entries.TryGetValue(key, out Entry e))
            {
                return ResolveForLanguage(CurrentLanguage, key, e);
            }
            return fallback ?? "";
        }

        public static string Format(string key, params object[] args)
        {
            string pattern = Get(key);
            if (args == null || args.Length == 0) return pattern;
            try
            {
                return string.Format(CultureInfo.InvariantCulture, pattern, args);
            }
            catch (FormatException)
            {
                return pattern;
            }
        }

        public static IEnumerable<string> GetAllKeys()
        {
            return Entries.Keys;
        }

        public static bool TryGetPair(string key, out string en, out string ko)
        {
            if (!string.IsNullOrEmpty(key) && Entries.TryGetValue(key, out Entry e))
            {
                en = e.en;
                ko = e.ko;
                return true;
            }
            en = null;
            ko = null;
            return false;
        }

        public static bool TryGetForLanguage(GameLanguage lang, string key, out string value)
        {
            if (!string.IsNullOrEmpty(key) && Entries.TryGetValue(key, out Entry e))
            {
                switch (lang)
                {
                    case GameLanguage.English:
                        value = e.en;
                        return !string.IsNullOrEmpty(value);
                    case GameLanguage.Korean:
                        value = e.ko;
                        return !string.IsNullOrEmpty(value);
                    case GameLanguage.Japanese:
                        return LocalizationTables.Japanese.TryGetValue(key, out value) && !string.IsNullOrEmpty(value);
                    case GameLanguage.TraditionalChinese:
                        return LocalizationTables.TraditionalChinese.TryGetValue(key, out value) && !string.IsNullOrEmpty(value);
                    case GameLanguage.Spanish:
                        return LocalizationTables.Spanish.TryGetValue(key, out value) && !string.IsNullOrEmpty(value);
                    case GameLanguage.Portuguese:
                        return LocalizationTables.Portuguese.TryGetValue(key, out value) && !string.IsNullOrEmpty(value);
                }
            }
            value = null;
            return false;
        }

        public static string FormatSeconds(float seconds)
        {
            return Format("unit_sec_fmt", seconds);
        }

        // -----------------------------------------------------------------
        // Catalog & Gameplay Helpers
        // -----------------------------------------------------------------

        public static string GetSkinName(string id, string fallback) =>
            GetOrFallback($"skin_{id}_name", fallback);

        public static string GetSkinDesc(string id, string fallback) =>
            GetOrFallback($"skin_{id}_desc", fallback);

        public static string GetHatName(string id, string fallback) =>
            GetOrFallback($"hat_{id}_name", fallback);

        public static string GetHatDesc(string id, string fallback) =>
            GetOrFallback($"hat_{id}_desc", fallback);

        public static string GetTrailName(string id, string fallback) =>
            GetOrFallback($"trail_{id}_name", fallback);

        public static string GetTrailDesc(string id, string fallback) =>
            GetOrFallback($"trail_{id}_desc", fallback);

        public static string GetSkyName(string id, string fallback) =>
            GetOrFallback($"sky_{id}_name", fallback);

        public static string GetSkyDesc(string id, string fallback) =>
            GetOrFallback($"sky_{id}_desc", fallback);

        public static string GetUpgradeName(UpgradeType type)
        {
            return type switch
            {
                UpgradeType.Magnet => Get("upg_magnet_name"),
                UpgradeType.Shield => Get("upg_shield_name"),
                UpgradeType.GoldenFish => Get("upg_golden_fish_name"),
                UpgradeType.Fever => Get("upg_fever_name"),
                _ => Get("upg_magnet_name")
            };
        }

        public static string GetUpgradeShortName(UpgradeType type)
        {
            return type switch
            {
                UpgradeType.Magnet => Get("upg_magnet_short"),
                UpgradeType.Shield => Get("upg_shield_short"),
                UpgradeType.GoldenFish => Get("upg_golden_fish_short"),
                UpgradeType.Fever => Get("upg_fever_short"),
                _ => Get("upg_magnet_short")
            };
        }

        public static string GetUpgradeDesc(UpgradeType type)
        {
            return type switch
            {
                UpgradeType.Magnet => Get("upg_magnet_desc"),
                UpgradeType.Shield => Get("upg_shield_desc"),
                UpgradeType.GoldenFish => Get("upg_golden_fish_desc"),
                UpgradeType.Fever => Get("upg_fever_desc"),
                _ => Get("upg_magnet_desc")
            };
        }

        public static string GetUpgradeStatLabel(UpgradeType type)
        {
            return type == UpgradeType.GoldenFish
                ? Get("upg_stat_spawn_rate")
                : Get("upg_stat_duration");
        }

        public static string GetMissionTitle(string missionId, string fallback) =>
            GetOrFallback($"mission_{missionId}_title", fallback);

        public static string GetMissionDesc(string missionId, string fallback) =>
            GetOrFallback($"mission_{missionId}_desc", fallback);

        public static string GetBiomeName(int tierIdx, bool isDayMode, bool isSunsetMode)
        {
            if (isSunsetMode)
            {
                return tierIdx switch
                {
                    0 => Get("biome_sunset_0"),
                    1 => Get("biome_sunset_1"),
                    2 => Get("biome_sunset_2"),
                    _ => Get("biome_sunset_3")
                };
            }
            if (isDayMode)
            {
                return tierIdx switch
                {
                    0 => Get("biome_day_0"),
                    1 => Get("biome_day_1"),
                    2 => Get("biome_day_2"),
                    _ => Get("biome_day_3")
                };
            }
            return tierIdx switch
            {
                0 => Get("biome_night_0"),
                1 => Get("biome_night_1"),
                2 => Get("biome_night_2"),
                _ => Get("biome_night_3")
            };
        }

        private static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>
        {
            // Common & Units
            { "lang_en", new Entry("ENGLISH", "ENGLISH") },
            { "lang_ko", new Entry("한국어", "한국어") },
            { "lang_ja", new Entry("日本語", "日本語") },
            { "lang_zh_tw", new Entry("繁體中文", "繁體中文") },
            { "lang_es", new Entry("ESPAÑOL", "ESPAÑOL") },
            { "lang_pt", new Entry("PORTUGUÊS", "PORTUGUÊS") },
            { "toggle_on", new Entry("ON", "켜짐") },
            { "toggle_off", new Entry("OFF", "꺼짐") },
            { "cancel", new Entry("CANCEL", "취소") },
            { "done", new Entry("DONE", "완료") },
            { "close", new Entry("CLOSE", "닫기") },
            { "save_name", new Entry("SAVE NAME", "이름 저장") },
            { "saved", new Entry("SAVED!", "저장됨!") },
            { "countdown_go", new Entry("GO!", "출발!") },
            { "unit_sec_fmt", new Entry("{0:F1}s", "{0:F1}초") },
            { "unit_sec_str_fmt", new Entry("{0}s", "{0}초") },
            { "unit_sec_delta_fmt", new Entry("+{0}s", "+{0}초") },
            { "best_meters_colon", new Entry("BEST: {0}m", "최고: {0}m") },

            // SettingsUI & Privacy
            { "settings_title", new Entry("SETTINGS", "설정") },
            { "settings_subtitle", new Entry("AUDIO, CONTROLS & PREFERENCES", "오디오, 조작 및 환경 설정") },
            { "settings_music", new Entry("BGM MUSIC", "배경음악") },
            { "settings_sfx", new Entry("SOUND FX", "효과음") },
            { "settings_haptics", new Entry("VIBRATION / HAPTICS", "진동 / 햅틱") },
            { "settings_language", new Entry("LANGUAGE", "언어") },
            { "settings_control_mode", new Entry("CONTROL MODE", "조작 방식") },
            { "ctrl_joystick", new Entry("JOYSTICK", "조이스틱") },
            { "ctrl_drag", new Entry("DRAG", "드래그") },
            { "ctrl_tilt", new Entry("TILT", "기울이기") },
            { "settings_replay_tutorial", new Entry("REPLAY TUTORIAL", "튜토리얼 다시 보기") },
            { "settings_tutorial_queued", new Entry("TUTORIAL QUEUED!", "다음 판 튜토리얼 예약됨!") },
            { "settings_privacy", new Entry("PRIVACY POLICY", "개인정보 처리방침") },
            { "toast_privacy_opened", new Entry("OPENING PRIVACY POLICY...", "개인정보 처리방침을 여는 중...") },
            { "settings_credits", new Entry("CAT CLIMB v1.0  •  STUDIO PAWPRINT", "CAT CLIMB v1.0  •  STUDIO PAWPRINT") },

            // Exit Confirm Modal
            { "exit_title", new Entry("EXIT GAME?", "게임을 종료할까요?") },
            { "exit_desc", new Entry("Your progress and fish coins are safely saved.", "모든 기록과 생선 코인은 안전하게 저장되었습니다.") },
            { "exit_stay", new Entry("STAY", "계속하기") },
            { "exit_quit", new Entry("EXIT", "종료") },

            // MainMenuUI
            { "menu_tap_to_play", new Entry("TAP TO PLAY", "터치하여 시작") },
            { "menu_shop", new Entry("SHOP", "상점") },
            { "menu_missions", new Entry("MISSIONS", "미션") },
            { "menu_ranking", new Entry("RANKING", "랭킹") },
            { "menu_badge_up", new Entry("UP!", "업!") },
            { "booster_shield", new Entry("SHIELD", "실드") },
            { "booster_spring", new Entry("SPRING", "스프링") },
            { "booster_ready", new Entry("READY!", "준비!") },
            { "toast_need_shield", new Entry("NEED {0} FISH FOR SHIELD!", "실드 구매에 생선 {0}마리 필요!") },
            { "toast_need_spring", new Entry("NEED {0} FISH FOR SUPER-SPRING!", "슈퍼 스프링에 생선 {0}마리 필요!") },
            { "toast_need_fish", new Entry("NEED {0} FISH COINS!", "생선 코인 {0}마리가 필요해요!") },

            // PauseUI
            { "pause_title", new Entry("PAUSED", "일시정지") },
            { "pause_sub", new Entry("TAKE A CATNAP", "잠시 냥휴식 중") },
            { "pause_continue", new Entry("CONTINUE", "계속하기") },
            { "pause_settings", new Entry("SETTINGS", "설정") },
            { "pause_main_menu", new Entry("MAIN MENU", "메인 메뉴") },

            // ReviveUI
            { "revive_title", new Entry("SECOND CHANCE?", "한 번 더 도전?") },
            { "revive_coin_btn", new Entry("REVIVE ({0} FISH)", "부활 (생선 {0}마리)") },
            { "revive_ad_btn", new Entry("WATCH AD REVIVE", "광고 보고 부활") },
            { "revive_skip", new Entry("NO THANKS", "괜찮아요") },

            // GameOverUI
            { "gameover_title", new Entry("GAME OVER", "게임 오버") },
            { "gameover_new_best", new Entry("NEW BEST RECORD!", "최고 기록 경신!") },
            { "gameover_near_best", new Entry("Only {0}m from your best!", "최고 기록까지 단 {0}m!") },
            { "gameover_best_climb", new Entry("BEST CLIMB: {0}m", "최고 등반: {0}m") },
            { "gameover_fish_earned", new Entry("+{0} FISH EARNED", "생선 +{0} 획득") },
            { "gameover_fish_and_mission", new Entry("+{0} FISH  •  {1} MISSION READY!", "생선 +{0}  •  달성 미션 {1}개!") },
            { "gameover_run_stats", new Entry("MAX COMBO: {0}x  •  WALL KICKS: {1}  •  MICE: {2}", "최대 콤보: {0}x  •  벽차기: {1}  •  처치: {2}") },
            { "gameover_nick_placeholder", new Entry("Enter nickname for this record...", "이 기록의 닉네임을 입력하세요...") },
            { "gameover_try_again", new Entry("TRY AGAIN", "다시 도전") },
            { "gameover_main_menu", new Entry("MAIN MENU", "메인 메뉴") },
            { "gameover_share", new Entry("SHARE CARD", "기록 공유") },
            { "share_card_new_best", new Entry("NEW BEST!", "최고 기록!") },
            { "share_card_subtitle", new Entry("CAN YOU BEAT MY CLIMB?", "내 기록에 도전해 봐!") },
            { "share_card_saved_toast", new Entry("SHARE CARD SAVED!", "공유 카드 저장 완료!") },
            { "share_card_text", new Entry("I climbed {0}m in Cat Climb! Can you beat my score?", "캣 클라임에서 {0}m 등반 성공! 내 기록에 도전해 봐!") },
            { "share_preview_title", new Entry("RECORD POSTER", "기록 공유 카드") },
            { "share_now_btn", new Entry("SHARE NOW", "지금 공유") },
            { "toast_record_saved", new Entry("RECORD SAVED AS '{0}'!", "'{0}' 이름으로 기록 저장됨!") },

            // GameplayHUDUI
            { "hud_fish_count", new Entry("FISH: {0}", "생선: {0}") },
            { "hud_fever_pct", new Entry("FEVER  {0}%", "피버  {0}%") },
            { "hud_fever_pct_ready", new Entry("FEVER  {0}%!", "피버  {0}%!") },
            { "hud_catnip_rush", new Entry("CATNIP RUSH! 2x", "캣닢 러시! 2배") },
            { "hud_magnet_name", new Entry("MAGNET", "자석") },
            { "hud_shield_name", new Entry("SHIELD", "실드") },
            { "hud_paused_suffix", new Entry("{0}: PAUSED", "{0}: 정지됨") },
            { "hud_timer_fmt", new Entry("{0}: {1:F1}s", "{0}: {1:F1}초") },
            { "hud_combo", new Entry("{0}x COMBO", "{0}x 콤보") },
            { "hud_streak", new Entry("{0}x STREAK!", "{0}x 연속!") },
            { "hud_on_fire", new Entry("{0}x ON FIRE!", "{0}x 불타오른다!") },
            { "hud_unstoppable", new Entry("{0}x UNSTOPPABLE!", "{0}x 무적 질주!") },
            { "hud_updraft_soon", new Entry("UPDRAFT SOON", "상승기류 예고") },
            { "hud_updraft_lift", new Entry("UPDRAFT! +LIFT", "상승기류! +부력") },
            { "hud_low_gravity", new Entry("LOW GRAVITY", "저중력 구간") },

            // ShopUI Navigation & Common
            { "shop_title_wardrobe", new Entry("CAT WARDROBE", "고양이 옷장") },
            { "shop_title_power", new Entry("POWER UPGRADES", "파워 업그레이드") },
            { "shop_tab_skins", new Entry("BREEDS", "품종") },
            { "shop_tab_hats", new Entry("HATS", "모자") },
            { "shop_tab_trails", new Entry("TRAILS", "트레일") },
            { "shop_tab_sky", new Entry("SKY", "하늘") },
            { "shop_tab_power", new Entry("POWER", "파워") },
            { "shop_cat_skins", new Entry("BREEDS", "품종") },
            { "shop_cat_hats", new Entry("HATS", "모자") },
            { "shop_cat_trails", new Entry("TRAILS", "트레일") },
            { "shop_cat_sky", new Entry("SKY", "하늘") },
            { "shop_locked", new Entry("LOCKED", "잠김") },
            { "shop_equipped", new Entry("EQUIPPED", "장착 중") },
            { "shop_owned", new Entry("OWNED", "보유 중") },
            { "shop_unlocked", new Entry("UNLOCKED", "해금됨") },
            { "shop_equip", new Entry("EQUIP", "장착하기") },
            { "shop_card_price_score", new Entry("{0} FISH • {1}m", "{0} 생선 • {1}m") },
            { "shop_stage_price_score", new Entry("{0} FISH  OR  {1}m", "{0} 생선  또는  {1}m") },
            { "shop_stage_price_only", new Entry("{0} FISH", "생선 {0}마리") },
            { "shop_unlock_preview_hint", new Entry("UNLOCK THIS ITEM TO PREVIEW & EQUIP", "미리보기 및 장착을 위해 아이템을 해금하세요") },
            { "shop_stage_loadout", new Entry("STAGE: {0}  •  {1}  •  {2}  •  {3}", "무대: {0}  •  {1}  •  {2}  •  {3}") },
            { "shop_stage_tag", new Entry("{0}  •  {1}  •  BEST: {2}m", "{0}  •  {1}  •  최고: {2}m") },
            { "shop_buy_equip", new Entry("BUY & EQUIP  •  {0} FISH", "구매 및 장착  •  생선 {0}") },
            { "shop_unlock_at", new Entry("UNLOCK AT {0}m OR {1} FISH", "{0}m 도달 또는 생선 {1}마리 필요") },
            { "shop_header_stats", new Entry("BEST: {0}m   •   FISH COINS: {1}", "최고: {0}m   •   보유 생선: {1}") },
            { "shop_coins_line", new Entry("FISH COINS: {0}", "보유 생선: {0}") },

            // ShopUI Power Upgrades
            { "upg_max", new Entry("MAX", "최대") },
            { "upg_maxed", new Entry("MAXED", "완료") },
            { "upg_max_lv", new Entry("MAX LV. {0}", "최고 LV. {0}") },
            { "upg_lv_progress", new Entry("LV. {0}/{1}", "LV. {0}/{1}") },
            { "upg_lv_spaced", new Entry("LV. {0} / {1}", "LV. {0} / {1}") },
            { "upg_stat_max", new Entry("{0}: {1} (MAX)", "{0}: {1} (최대)") },
            { "upg_stat_step", new Entry("{0} -> {1} ({2})", "{0} -> {1} ({2})") },
            { "upg_btn_upgrade", new Entry("UPGRADE", "강화") },
            { "upg_btn_need", new Entry("NEED", "부족") },
            { "upg_stage_tag", new Entry("POWER UPGRADE  -  LV. {0}/{1}", "파워 업그레이드  -  LV. {0}/{1}") },
            { "upg_loadout_max", new Entry("{0}: {1} (MAXED OUT)", "{0}: {1} (최대 레벨 달성)") },
            { "upg_loadout_next", new Entry("NEXT: {0} -> {1} ({2})", "다음: {0} -> {1} ({2})") },
            { "upg_cta_max", new Entry("MAX LEVEL REACHED", "최대 레벨 도달") },
            { "upg_cta_buy", new Entry("UPGRADE TO LV. {0} - {1} FISH", "LV. {0} 강화 - 생선 {1}") },
            { "upg_cta_need", new Entry("NEED {0} FISH FOR LV. {1}", "LV. {1} 강화에 생선 {0}마리 필요") },
            { "upg_toast_lvlup", new Entry("{0} LV.{1}!", "{0} LV.{1} 달성!") },
            { "upg_magnet_name", new Entry("FISH MAGNET", "생선 자석") },
            { "upg_magnet_short", new Entry("MAGNET", "자석") },
            { "upg_magnet_desc", new Entry("Pulls distant Fish Treats toward your cat for longer after each pickup.", "자석 아이템 획득 시 멀리 있는 생선을 더 오래 끌어당깁니다.") },
            { "upg_shield_name", new Entry("CATNIP SHIELD", "캣닢 실드") },
            { "upg_shield_short", new Entry("SHIELD", "실드") },
            { "upg_shield_desc", new Entry("Extends protective Shield bubbles from pickups and pre-run boosters.", "획득 및 출발 부스터로 얻는 보호막 버블 지속 시간이 늘어납니다.") },
            { "upg_golden_fish_name", new Entry("GOLDEN FISH LUCK", "황금 생선 행운") },
            { "upg_golden_fish_short", new Entry("GOLD LUCK", "황금 행운") },
            { "upg_golden_fish_desc", new Entry("Increases 5x Golden Fish spawn rate on risky moving and fragile platforms.", "움직이는·부서지는 발판 위 5배 황금 생선 등장 확률이 올라갑니다.") },
            { "upg_fever_name", new Entry("CATNIP RUSH", "캣닢 러시") },
            { "upg_fever_short", new Entry("FEVER", "피버") },
            { "upg_fever_desc", new Entry("Extends invincible 2x Fish Fever Mode duration once the gauge fills.", "게이지 완충 시 발동하는 무적·생선 2배 피버 모드가 더 오래 지속됩니다.") },
            { "upg_stat_duration", new Entry("DURATION", "지속 시간") },
            { "upg_stat_spawn_rate", new Entry("SPAWN RATE", "등장 확률") },

            // Cat Skins (9)
            { "skin_orange_name", new Entry("Orange Tabby", "치즈 태비") },
            { "skin_orange_desc", new Entry("Classic ginger mackerel tabby with white socks.", "하얀 양말을 신은 클래식 치즈 고양이입니다.") },
            { "skin_calico_name", new Entry("Calico Cat", "삼색 고양이") },
            { "skin_calico_desc", new Entry("Lucky tri-color coat of snow white, orange & black.", "흰색, 주황, 검은 얼룩이 어우러진 행운의 삼색냥입니다.") },
            { "skin_siamese_name", new Entry("Siamese Cat", "샴 고양이") },
            { "skin_siamese_desc", new Entry("Regal cream coat with dark chocolate seal points.", "크림빛 털과 진한 초코 포인트가 매력적인 우아한 샴입니다.") },
            { "skin_bengal_name", new Entry("Bengal Leopard", "벵갈 표범냥") },
            { "skin_bengal_desc", new Entry("Wild honey coat with dark rosettes & neon emerald eyes.", "황금빛 표범 무늬와 빛나는 에메랄드 눈을 지녔습니다.") },
            { "skin_russian_blue_name", new Entry("Russian Blue", "러시안 블루") },
            { "skin_russian_blue_desc", new Entry("Plush silver-slate coat & vivid jade emerald eyes.", "은빛 도는 푸른 털과 신비로운 초록 눈동자가 돋보입니다.") },
            { "skin_persian_name", new Entry("Persian Snow", "페르시안 화이트") },
            { "skin_persian_desc", new Entry("Luxurious fluffy cloud fur with aristocratic copper eyes.", "구름처럼 폭신한 하얀 털을 가진 고귀한 페르시안입니다.") },
            { "skin_maine_coon_name", new Entry("Maine Coon", "메인 쿤") },
            { "skin_maine_coon_desc", new Entry("Giant lynx-tipped forest hunter built for soaring leaps.", "높은 도약에 특화된 듬직한 숲의 거대 고양이입니다.") },
            { "skin_tuxedo_name", new Entry("Tuxedo Cat", "턱시도 냥이") },
            { "skin_tuxedo_desc", new Entry("Dapper jet-black coat with a snowy white bib.", "깔끔한 정장을 차려입은 듯한 신사 턱시도 고양이입니다.") },
            { "skin_lucky_cat_name", new Entry("Maneki-Neko", "마네키네코") },
            { "skin_lucky_cat_desc", new Entry("Mythic 24K gold Maneki-Neko with scarlet bib & Koban coin.", "금화와 복을 불러오는 전설의 24K 황금 고양이입니다.") },

            // Hats (9)
            { "hat_none_name", new Entry("No Hat", "모자 없음") },
            { "hat_none_desc", new Entry("Natural feline ears in the wind.", "바람을 가르는 귀여운 본연의 고양이 귀입니다.") },
            { "hat_party_name", new Entry("Party Cone Hat", "파티 고깔모자") },
            { "hat_party_desc", new Entry("Festive polka-dot celebration cone!", "신나는 도트 무늬 파티 고깔모자입니다!") },
            { "hat_chef_name", new Entry("Chef Toque", "셰프 모자") },
            { "hat_chef_desc", new Entry("Crisp white 5-star culinary toque for gourmet jump masters.", "미식가 점프 마스터를 위한 새하얀 요리사 모자입니다.") },
            { "hat_ninja_band_name", new Entry("Shinobi Headband", "닌자 머리띠") },
            { "hat_ninja_band_desc", new Entry("Flowing crimson headband of agility.", "민첩한 벽타기를 뽐내는 붉은 시노비 머리띠입니다.") },
            { "hat_wizard_name", new Entry("Wizard Star Hat", "별빛 마법사 모자") },
            { "hat_wizard_desc", new Entry("Stitched midnight-violet cone woven with cosmic stardust.", "우주의 별가루로 수놓은 신비한 마법사 모자입니다.") },
            { "hat_crown_name", new Entry("Royal Gold Crown", "황금 왕관") },
            { "hat_crown_desc", new Entry("Fit for the ruler of the rooftops!", "지붕 위의 진정한 제왕에게 어울리는 황금 왕관입니다!") },
            { "hat_viking_name", new Entry("Viking Helmet", "바이킹 투구") },
            { "hat_viking_desc", new Entry("Forged steel horned war cap of the fearless Nordic climber.", "겁 없는 등반가를 위한 강철 뿔 바이킹 투구입니다.") },
            { "hat_pirate_name", new Entry("Pirate Captain Hat", "해적 선장 모자") },
            { "hat_pirate_desc", new Entry("Golden-trimmed corsair bicorne with skull-and-crossbones.", "황금 장식이 빛나는 카리스마 해적 선장 모자입니다.") },
            { "hat_astro_name", new Entry("Space Cat Visor", "우주비행사 헬멧") },
            { "hat_astro_desc", new Entry("Pressurized bubble visor for orbit.", "우주 궤도 탐험을 위한 투명 기압 헬멧입니다.") },

            // Trails (9)
            { "trail_none_name", new Entry("No Trail", "트레일 없음") },
            { "trail_none_desc", new Entry("Stealthy steps with zero trace.", "흔적 없이 조용히 벽을 오르는 기본 상태입니다.") },
            { "trail_mint_name", new Entry("Mint Breeze Trail", "민트 산들바람") },
            { "trail_mint_desc", new Entry("Refreshing emerald breeze ribbon of crisp fresh herbs.", "점프할 때마다 상쾌한 민트빛 바람이 감쌉니다.") },
            { "trail_sakura_name", new Entry("Sakura Petal Trail", "벚꽃 꽃잎") },
            { "trail_sakura_desc", new Entry("Soft pink blossom ribbon in flight.", "하늘을 날며 분홍빛 벚꽃잎이 흩날립니다.") },
            { "trail_ember_name", new Entry("Ember Flame Trail", "불꽃 잔상") },
            { "trail_ember_desc", new Entry("Fierce volcanic flame jet burning behind each leap.", "도약할 때마다 강렬한 화염의 궤적이 남습니다.") },
            { "trail_starlight_name", new Entry("Golden Starlight", "황금 별빛") },
            { "trail_starlight_desc", new Entry("Radiant golden comet tail.", "반짝이는 황금빛 혜성 꼬리가 뒤따릅니다.") },
            { "trail_frost_name", new Entry("Frost Crystal Trail", "얼음 결정") },
            { "trail_frost_desc", new Entry("Sub-zero blizzard vortex leaving glittering ice crystals.", "차가운 눈보라와 얼음 결정이 영롱하게 빛납니다.") },
            { "trail_cyber_name", new Entry("Cyber Neon Trail", "사이버 네온") },
            { "trail_cyber_desc", new Entry("Electric cyan plasma stream.", "짜릿한 시안빛 플라즈마 네온 줄기가 뻗어나갑니다.") },
            { "trail_void_name", new Entry("Void Shadow Trail", "공허 그림자") },
            { "trail_void_desc", new Entry("Abyssal singularity tear rippling with dark matter.", "신비로운 암흑 물질의 파동이 일렁입니다.") },
            { "trail_rainbow_name", new Entry("Rainbow Nyan Trail", "무지개 냥트레일") },
            { "trail_rainbow_desc", new Entry("Legendary technicolor candy comet ribbon.", "전설의 일곱 빛깔 무지개 혜성 리본입니다.") },

            // Sky Themes (3)
            { "sky_night_name", new Entry("Night Mode", "밤 하늘") },
            { "sky_night_desc", new Entry("Cozy midnight alley, glowing neon windows & twilight aurora.", "네온 창문과 별빛 오로라가 빛나는 아늑한 밤 골목입니다.") },
            { "sky_day_name", new Entry("Day Mode", "낮 하늘") },
            { "sky_day_desc", new Entry("Sunny morning alley, bright cerulean sky & fluffy white cloud sea.", "맑은 푸른 하늘과 포근한 뭉게구름이 펼쳐진 아침입니다.") },
            { "sky_sunset_name", new Entry("Sunset Dusk Mode", "노을 하늘") },
            { "sky_sunset_desc", new Entry("Warm golden hour dusk, glowing amber twilight and violet skyline.", "따뜻한 호박빛 노을과 보랏빛 황혼이 물든 저녁 하늘입니다.") },

            // Daily Missions (UI & 12 templates)
            { "mission_title", new Entry("DAILY MISSIONS", "일일 미션") },
            { "mission_claimed", new Entry("CLAIMED", "수령 완료") },
            { "mission_claim_btn", new Entry("CLAIM\n+{0}", "받기\n+{0}") },
            { "mission_reward_chip", new Entry("+{0} FISH", "생선 +{0}") },
            { "mission_desc_reward", new Entry("{0}  •  Reward: +{1} Fish", "{0}  •  보상: 생선 +{1}") },
            { "mission_summary", new Entry("COMPLETED: {0}/{1}   •   RESETS IN {2:D2}h {3:D2}m", "완료: {0}/{1}   •   초기화까지 {2}시간 {3:D2}분") },
            { "mission_climb_35_title", new Entry("Warmup Climb", "가벼운 몸풀기") },
            { "mission_climb_35_desc", new Entry("Reach 35m in height", "35m 높이 도달하기") },
            { "mission_climb_90_title", new Entry("Rooftop Sprinter", "지붕 질주자") },
            { "mission_climb_90_desc", new Entry("Reach 90m in height", "90m 높이 도달하기") },
            { "mission_climb_180_title", new Entry("Stratosphere Cat", "성층권 고양이") },
            { "mission_climb_180_desc", new Entry("Reach 180m in height", "180m 높이 도달하기") },
            { "mission_fish_run_12_title", new Entry("Snack Grabber", "간식 사냥꾼") },
            { "mission_fish_run_12_desc", new Entry("Collect 12 Fish in one run", "한 판에 생선 12마리 모으기") },
            { "mission_fish_daily_35_title", new Entry("Fish Feast", "생선 만찬") },
            { "mission_fish_daily_35_desc", new Entry("Collect 35 Fish today", "오늘 생선 35마리 모으기") },
            { "mission_fish_daily_75_title", new Entry("Gourmet Hunter", "미식가 냥이") },
            { "mission_fish_daily_75_desc", new Entry("Collect 75 Fish today", "오늘 생선 75마리 모으기") },
            { "mission_kicks_20_title", new Entry("Wall Acrobat", "벽타기 곡예사") },
            { "mission_kicks_20_desc", new Entry("Perform 20 Wall-Kicks today", "오늘 벽차기 20회 성공하기") },
            { "mission_kicks_50_title", new Entry("Parkour Ninja", "파쿠르 닌자") },
            { "mission_kicks_50_desc", new Entry("Perform 50 Wall-Kicks today", "오늘 벽차기 50회 성공하기") },
            { "mission_combo_5_title", new Entry("Rhythm Jumper", "리듬 점퍼") },
            { "mission_combo_5_desc", new Entry("Reach a 5x Jump Combo", "5연속 점프 콤보 달성하기") },
            { "mission_combo_9_title", new Entry("Unstoppable Flow", "거침없는 흐름") },
            { "mission_combo_9_desc", new Entry("Reach a 9x Jump Combo", "9연속 점프 콤보 달성하기") },
            { "mission_runs_3_title", new Entry("Persistent Paws", "끈기 있는 발바닥") },
            { "mission_runs_3_desc", new Entry("Play 3 climb runs today", "오늘 등반 3회 플레이하기") },
            { "mission_mice_3_title", new Entry("Mouse Patrol", "순찰대 출동") },
            { "mission_mice_3_desc", new Entry("Defeat 3 Enemies today", "오늘 적 3마리 처치하기") },

            // DailyRewardUI
            { "daily_title", new Entry("DAILY LOGIN BONUS", "출석 체크 보너스") },
            { "daily_sub_ready", new Entry("DAY {0} STREAK BONUS READY!", "{0}일차 연속 출석 보너스 도착!") },
            { "daily_sub_tomorrow", new Entry("COME BACK TOMORROW FOR DAY {0}!", "내일 {0}일차 보상을 받으러 오세요!") },
            { "daily_day_num", new Entry("DAY {0}", "{0}일차") },
            { "daily_reward_fish", new Entry("+{0} FISH", "생선 +{0}") },
            { "daily_claimed", new Entry("CLAIMED", "수령 완료") },
            { "daily_today", new Entry("TODAY!", "오늘 보상!") },
            { "daily_mega", new Entry("MEGA BONUS", "메가 보너스") },
            { "daily_locked", new Entry("LOCKED", "잠김") },
            { "daily_claim_cta", new Entry("CLAIM +{0} FISH!", "생선 +{0} 받기!") },
            { "daily_awesome", new Entry("AWESOME!", "확인!") },

            // RankingUI
            { "ranking_title", new Entry("TOP CLIMBERS", "명예의 전당") },
            { "ranking_tab_offline", new Entry("MY RECORDS", "내 기록") },
            { "ranking_tab_online", new Entry("GLOBAL ONLINE", "글로벌 랭킹") },
            { "ranking_sub_offline", new Entry("OFFLINE PERSONAL LOG  •  TOP 12 RUNS", "오프라인 개인 기록  •  상위 12개") },
            { "ranking_summary_offline", new Entry("PERSONAL BEST: {0}m   •   TOTAL RUNS: {1}   •   TOP-5 AVG: {2}m", "최고: {0}m   •   총 도전: {1}회   •   상위 5 평균: {2}m") },
            { "ranking_best_tag", new Entry("BEST RECORD  •  {0}  •  {1} FISH  •  x{2}", "최고 기록  •  {0}  •  생선 {1}  •  x{2}") },
            { "ranking_entry_sub", new Entry("{0}  •  {1} FISH  •  MAX x{2}", "{0}  •  생선 {1}  •  최대 x{2}") },
            { "ranking_all_time_best", new Entry("ALL-TIME BEST", "역대 최고") },
            { "ranking_empty_slot", new Entry("--- EMPTY SLOT ---", "--- 빈 기록 슬롯 ---") },
            { "ranking_no_record", new Entry("NO RECORD YET", "아직 기록 없음") },
            { "ranking_syncing", new Entry("SYNCING GLOBAL LEADERBOARD...", "글로벌 순위표 동기화 중...") },
            { "ranking_sync_done", new Entry("SYNC COMPLETE", "동기화 완료") },
            { "ranking_online_connected", new Entry("GOOGLE ACCOUNT CONNECTED  •  ONLINE", "구글 계정 연동됨  •  온라인") },
            { "ranking_online_offline", new Entry("NOT SIGNED IN  •  OFFLINE", "로그인되지 않음  •  오프라인") },
            { "ranking_auth_title_req", new Entry("GOOGLE SIGN-IN REQUIRED", "구글 로그인 필요") },
            { "ranking_auth_title_empty", new Entry("NO ONLINE RECORDS YET", "아직 온라인 기록이 없어요") },
            { "ranking_auth_sub_signed", new Entry("Signed in with Google, but no global records have been uploaded yet.", "구글 계정에 로그인되었지만 아직 업로드된 글로벌 기록이 없습니다.") },
            { "ranking_auth_sub_guest", new Entry("Online Ranking is empty because you are not signed in.\nSign in with your Google Account to upload your record and view global rankings.", "로그인되지 않아 온라인 랭킹이 비어 있습니다.\nGoogle 계정으로 로그인하여 기록을 올리고 글로벌 랭킹을 확인하세요.") },
            { "ranking_google_btn", new Entry("G  SIGN IN WITH GOOGLE", "G  Google 계정으로 로그인") },
            { "ranking_summary_guest", new Entry("SIGN IN WITH GOOGLE TO VIEW & COMPETE IN ONLINE RANKINGS", "Google 로그인 후 글로벌 랭킹에서 경쟁해 보세요") },
            { "ranking_summary_empty", new Entry("NO ONLINE RECORDS FOUND YET", "아직 등록된 온라인 기록이 없습니다") },
            { "ranking_summary_rival", new Entry("GLOBAL RANK: #{0}/{1}   •   NEXT RIVAL: {2} (+{3}m to pass!)", "글로벌 {0}/{1}위   •   다음 목표: {2} (+{3}m 추월!)") },
            { "ranking_summary_first", new Entry("GLOBAL RANK: #1/{0}   •   YOU RULE THE ROOFTOPS ({1}m)!", "글로벌 #1/{0}위   •   지붕 위의 최강 고양이 ({1}m)!") },
            { "ranking_modal_title", new Entry("SET CLIMBER NICKNAME", "등반가 닉네임 설정") },
            { "ranking_modal_placeholder", new Entry("Enter nickname (max 14 chars)...", "닉네임 입력 (최대 14자)...") },
            { "ranking_toast_signin_unconnected", new Entry("GOOGLE SIGN-IN NOT CONNECTED YET", "Google 로그인 기능이 아직 연결되지 않았습니다") },

            // TutorialUI
            { "tut_1_joy_title", new Entry("ONE-HAND JOYSTICK", "한 손 조이스틱") },
            { "tut_1_joy_desc", new Entry("Drag the center stick left or right to move", "중앙 조이스틱을 좌우로 드래그해 이동하세요") },
            { "tut_1_tilt_title", new Entry("TILT TO STEER", "기울여 조작하기") },
            { "tut_1_tilt_desc", new Entry("Tilt your phone left or right to guide your cat", "휴대폰을 좌우로 기울여 고양이를 조종하세요") },
            { "tut_1_drag_title", new Entry("DRAG TO STEER", "드래그로 이동") },
            { "tut_1_drag_desc", new Entry("Hold and drag horizontally to guide your cat", "화면을 좌우로 드래그해 고양이를 조종하세요") },
            { "tut_2_joy_title", new Entry("HOLD TO CLIMB WALL", "벽 타기") },
            { "tut_2_joy_desc", new Entry("Keep holding the stick on a wall to climb up", "벽 쪽으로 스틱을 계속 밀면 위로 타고 올라가요") },
            { "tut_2_other_title", new Entry("TOUCH WALL TO CLIMB", "벽에 붙어 오르기") },
            { "tut_2_other_desc", new Entry("Hold against either wall to scamper upward", "양쪽 벽에 붙어 밀면 위를 향해 재빠르게 올라가요") },
            { "tut_3_joy_title", new Entry("TAP TO JUMP & ATTACK!", "탭하여 점프 & 공격!") },
            { "tut_3_joy_desc", new Entry("Tap the stick to Jump, Wall-Kick, or Attack in midair!", "스틱을 탭해 점프, 벽차기, 공중 할퀴기를 날리세요!") },
            { "tut_3_other_title", new Entry("TAP TO WALL-KICK!", "탭하여 벽차기!") },
            { "tut_3_other_desc", new Entry("Tap or release on a wall to leap across!", "벽에서 탭하거나 떼면 반대편으로 도약해요!") },
            { "tut_4_title", new Entry("CLIMB HIGH & AVOID SPIKES!", "가시를 피해 높이 오르세요!") },
            { "tut_4_desc", new Entry("You're all set! Reach for the stars!", "준비 완료! 저 높은 별빛까지 힘차게 올라가세요!") },

            // Biomes & Gimmick Toasts
            { "biome_night_0", new Entry("ALLEY DAWN", "새벽 골목길") },
            { "biome_night_1", new Entry("ROOFTOPS SUNSET", "노을 진 지붕") },
            { "biome_night_2", new Entry("STRATOSPHERE", "성층권 구름") },
            { "biome_night_3", new Entry("DEEP SPACE", "깊은 우주") },
            { "biome_day_0", new Entry("SUNNY ALLEY", "햇살 골목길") },
            { "biome_day_1", new Entry("BLUE SKYLINE", "푸른 스카이라인") },
            { "biome_day_2", new Entry("STRATOSPHERE", "푸른 성층권") },
            { "biome_day_3", new Entry("COSMIC ORBIT", "우주 궤도") },
            { "biome_sunset_0", new Entry("SUNSET ALLEY", "황혼 골목길") },
            { "biome_sunset_1", new Entry("DUSK SKYLINE", "석양 스카이라인") },
            { "biome_sunset_2", new Entry("TWILIGHT", "보랏빛 황혼") },
            { "biome_sunset_3", new Entry("COSMIC NIGHT", "별밤 우주") },
            { "biome_toast_crows", new Entry("{0}! SLASH CROWS!", "{0} 진입! 까마귀를 베어내세요!") },
            { "biome_toast_updrafts", new Entry("{0}! CATCH UPDRAFTS!", "{0} 진입! 상승기류를 타세요!") },
            { "biome_toast_lowgrav", new Entry("{0}! LOW GRAVITY!", "{0} 진입! 저중력 구간!") },
            { "biome_toast_generic", new Entry("BIOME: {0}!", "구역: {0}!") },

            // Milestones & In-Game Toasts / Floating Text
            { "milestone_25", new Entry("25m REACHED!", "25m 돌파!") },
            { "milestone_50", new Entry("50m SKY HIGH!", "50m 하늘 높이!") },
            { "milestone_75", new Entry("75m CLOUD SURFER!", "75m 구름 타기!") },
            { "milestone_100", new Entry("100m STRATOSPHERE!", "100m 성층권 진입!") },
            { "milestone_150", new Entry("150m MESOSPHERE!", "150m 중간권 돌파!") },
            { "milestone_200", new Entry("200m SPACE CAT!", "200m 우주 고양이!") },
            { "milestone_other", new Entry("{0}m CLIMBED!", "{0}m 등반 달성!") },
            { "new_best_record", new Entry("NEW BEST RECORD!", "최고 기록 경신!") },

            { "floating_boing", new Entry("BOING!", "통통!") },
            { "floating_super_boost", new Entry("SUPER BOOST!", "슈퍼 부스트!") },
            { "floating_magnet_saved", new Entry("MAGNET SAVED!", "자석 연장!") },
            { "floating_magnet", new Entry("MAGNET!", "생선 자석!") },
            { "floating_shield_saved", new Entry("SHIELD SAVED!", "실드 연장!") },
            { "floating_catnip_rush", new Entry("CATNIP RUSH!", "캣닢 러시!") },
            { "floating_fever_smash", new Entry("FEVER SMASH!", "피버 격파!") },
            { "floating_clang", new Entry("CLANG!", "챙!") },
            { "floating_saved", new Entry("SAVED!", "방어!") },
            { "floating_crow_slash", new Entry("CROW SLASH! +{0}", "까마귀 베기! +{0}") },
            { "floating_gold_2x", new Entry("2x +{0} GOLD!", "2배 +{0} 황금!") },
            { "floating_gold", new Entry("+{0} GOLD!", "+{0} 황금!") },
            { "floating_fish_2x", new Entry("2x +{0}!", "2배 +{0}!") },

            { "toast_catnip_shield", new Entry("CATNIP SHIELD!", "캣닢 실드 발동!") },
            { "toast_catnip_rush", new Entry("CATNIP RUSH! 2x FISH!", "캣닢 러시! 생선 2배!") },
            { "toast_shield_blocked", new Entry("SHIELD BLOCKED HIT!", "실드가 공격을 막았어요!") },
            { "toast_combo_3", new Entry("3x COMBO!", "3연속 콤보!") },
            { "toast_combo_5", new Entry("5x STREAK!", "5연속 질주!") },
            { "toast_combo_fire", new Entry("ON FIRE!", "불타오른다!") },
            { "toast_combo_unstoppable", new Entry("UNSTOPPABLE!", "무적 콤보!") },
            { "toast_combo_unstoppable_n", new Entry("{0}x UNSTOPPABLE!", "{0}x 무적 콤보!") },
            { "toast_combo_bonus_fish", new Entry("{0}  +{1} FISH", "{0}  생선 +{1}") },

            // PlayGamesLeaderboardService
            { "gpgs_import_needed", new Entry("IMPORT GPGS v2 SDK IN STEP 2 TO ENABLE PLAY GAMES LOGIN", "Play Games 로그인을 위해 GPGS v2 SDK를 설치해 주세요") },
            { "gpgs_auth_missing", new Entry("GPGS v2 AUTH METHOD NOT FOUND", "GPGS v2 인증 메서드를 찾을 수 없습니다") },
            { "gpgs_signed_in", new Entry("SIGNED IN WITH GOOGLE PLAY GAMES!", "Google Play Games 로그인 성공!") },
            { "gpgs_cancelled", new Entry("GOOGLE PLAY SIGN-IN CANCELLED", "Google Play 로그인이 취소되었습니다") },
        };
    }
}
