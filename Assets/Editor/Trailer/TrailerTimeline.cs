using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static Deadline4Sec.EditorTools.Trailer.Shapes;
using Clip = Deadline4Sec.EditorTools.Trailer.TrailerSources.Clip;

namespace Deadline4Sec.EditorTools.Trailer
{
    // The 16:9 trailer (게임 홍보영상 구현 구성안-가로.md): what is on screen at
    // every moment. Sections sit on the music's 140 BPM grid from 10 s on.
    // Gameplay is shown as framed comic panels (white border, shadow, pink
    // accent, a few degrees of tilt) on black, never stretched to 16:9.
    public sealed class TrailerTimeline
    {
        public const float Duration = 57f;
        public const float Beat = 60f / 140f;

        // Section starts (s).
        public const float B0 = 4f, C0 = 10f, D0 = C0 + 18 * Beat, E0 = D0 + 14 * Beat, F0 = E0 + 30 * Beat,
            G0 = F0 + 16 * Beat, H0 = G0 + 12 * Beat, I0 = 52f;

        // Palette (from the promo panel).
        public static readonly Color Black = new Color(0f, 0f, 0f);
        public static readonly Color Ink = new Color(0.04f, 0.02f, 0.05f);
        public static readonly Color Pink = new Color(1f, 0.18f, 0.55f);
        public static readonly Color HotPink = new Color(1f, 0.33f, 0.66f);
        public static readonly Color PalePink = new Color(1f, 0.84f, 0.92f);
        public static readonly Color White = Color.white;
        public static readonly Color StripeDark = new Color(0.22f, 0.07f, 0.17f);
        public static readonly Color Purple = new Color(0.62f, 0.25f, 1f);
        public static readonly Color Crimson = new Color(0.78f, 0.08f, 0.2f);
        public static readonly Color Orange = new Color(1f, 0.55f, 0.12f);
        public static readonly Color Gold = new Color(1f, 0.78f, 0.25f);
        public static readonly Color Cyber = new Color(0.25f, 1f, 0.45f);
        public static readonly Color Void = new Color(0.66f, 0.35f, 1f);

        // Crops of a 1080×1920 capture (uv, origin bottom-left).
        private static readonly Rect TimerHud = new Rect(0.20f, 0.872f, 0.60f, 0.118f);
        private static readonly Rect ComboHud = new Rect(0.655f, 0.115f, 0.33f, 0.14f);
        // Result: GAME OVER, score, NEW BEST (not the reward / status lines).
        private static readonly Rect ResultCard = new Rect(0.04f, 0.40f, 0.92f, 0.47f);
        // Ranking: the title and the ten rows (not RETRY / FINISH).
        private static readonly Rect RankingCard = new Rect(0.04f, 0.40f, 0.92f, 0.50f);

        private readonly TrailerSources src;
        private TrailerCanvas c;

        // Footage (clip, start, length) — see Recordings/Promo/*_events.json.
        private readonly Clip bKill, bNear, cLane, cJumpSlide, cStomp, cHoming, cChain, dRush,
            eRail, eCathedral, eClock, fStar, fCyber, fEclipse, hResult, hRanking;
        private readonly Clip[] g;

        public TrailerTimeline(TrailerSources sources)
        {
            src = sources;
            bKill = src.Get("Core", 67.95f, 3.2f);        // 0.15 s left → lane kill (70.80) → 4.00
            bNear = src.Get("Core", 4.95f, 2.8f);         // 0.85 s left → near miss (6.03) → kill (6.73)
            cLane = src.Get("Core", 7.45f, 3 * Beat);     // lane attacks 7.83, 8.32
            cJumpSlide = src.Get("Core", 43.95f, 4 * Beat); // jump 44.20 (near miss), slide 45.17 (near miss)
            cStomp = src.Get("Stomp", 10.95f, 3 * Beat);  // stomp 11.23
            cHoming = src.Get("Stomp", 5.85f, 3 * Beat);  // jump, 4 homing kills
            cChain = src.Get("Stomp", 8.80f, 5 * Beat);   // 8-kill homing chain
            dRush = src.Get("ReaperRush", 56.40f, 14 * Beat); // pickup 57.68, rush kill 59.67
            eRail = src.Get("Railway", 7.05f, 10 * Beat); // train ramp → roof
            eCathedral = src.Get("Cathedral", 68.55f, 10 * Beat); // wall run 69.1–71.8
            eClock = src.Get("Clockwork", 46.15f, 10 * Beat); // air route up (46.77)
            fStar = src.Get("Skin_Starlight", 9.30f, 6 * Beat);
            fCyber = src.Get("Skin_CyberDeath", 13.95f, 6 * Beat);
            fEclipse = src.Get("Skin_Eclipse", 28.40f, 6 * Beat);
            hResult = src.Get("Result", 52.55f, 2.2f);    // count-up, NEW BEST (≈53.0)
            hRanking = src.Get("Result", 54.6f, 2.6f);
            float cut = 1.5f * Beat;
            g = new[]
            {
                src.Get("Core", 69.85f, cut),        // timer 0.x
                src.Get("Core", 70.50f, cut),        // kill → 4.00
                src.Get("Stomp", 9.25f, cut),        // homing
                src.Get("Stomp", 13.85f, cut),       // stomp 14.13
                src.Get("Core", 62.30f, cut),        // jump near miss 62.75
                src.Get("Stomp", 45.05f, cut),       // stomp, high combo
                src.Get("Skin_Eclipse", 28.45f, cut),// chain
                src.Get("ReaperRush", 38.20f, cut),  // reaper rush kill 38.57
            };
        }

        public void Draw(TrailerCanvas canvas, float t)
        {
            c = canvas;
            c.BeginFrame();
            c.Poly("bg").Add(Quad(-10, -10, 1930, 1090), Black);
            if (t < B0) Opening(t);
            else if (t < C0) Rule(t);
            else if (t < D0) Montage(t);
            else if (t < E0) Rush(t);
            else if (t < F0) Areas(t);
            else if (t < G0) Skins(t);
            else if (t < H0) Climax(t);
            else if (t < I0) Results(t);
            else Ending(t);
        }

        // ================= 0–4 s: the 4-second hook =================

        private void Opening(float t)
        {
            DangerBand("op_band_top", 150f, 90f, -8f, t * 60f, 0.35f);
            DangerBand("op_band_bottom", 930f, 90f, -8f, -t * 60f, 0.35f);
            float[] at = { 0.35f, 0.95f, 1.55f, 2.15f, 2.75f };
            string[] value = { "4.00", "3.35", "2.71", "1.86", "0.92" };
            int step = -1;
            for (int i = 0; i < at.Length; i++)
                if (t >= at[i]) step = i;
            if (step >= 0)
            {
                float punch = 1f + 0.12f * (1f - EaseOutCubic((t - at[step]) / 0.18f));
                bool critical = step == at.Length - 1;
                Texture2D frame = src.Still("Assets/Art/2D/Generated/hud_timer_frame.png");
                float frameW = 980f;
                c.Texture("op_frame", frame, new Vector2(960, 440), new Vector2(frameW, frameW * frame.height / frame.width), 0f,
                    critical ? new Color(1f, 0.55f, 0.7f) : Color.white, null, punch);
                var s = TrailerCanvas.Style("HiKR", 230f, critical ? HotPink : White);
                s.italic = true;
                s.outline = 0.15f;
                s.shadow = 1f;
                c.Text("op_timer", value[step], s, new Vector2(960, 430), 0f, 1f, punch);
            }
            if (t >= 0.95f)
            {
                float a = Inv(0.95f, 1.25f, t);
                var s = TrailerCanvas.Style("RedSpirit", 84f, White);
                s.outline = 0.2f;
                s.shadow = 1f;
                c.Text("op_caption", "남은 시간은 단 <color=#FF4FA8>4초.</color>", s, new Vector2(960, 760 + 20 * (1 - EaseOutCubic(a))), 0f, a);
            }
            // The slash that cuts into gameplay.
            if (t >= 3.55f)
            {
                float k = EaseOutQuart(Inv(3.55f, 3.75f, t));
                Vector2 a0 = new Vector2(-100, 1000), a1 = new Vector2(2020, 80);
                Slash("op_slash", a0, Vector2.Lerp(a0, a1, k), 1f - Inv(3.85f, 4f, t));
            }
            if (t >= 3.85f)
                Flash("op_flash", Inv(3.85f, 3.92f, t) * (1f - Inv(3.95f, 4f, t)));
        }

        // ================= 4–10 s: a kill / a near miss buys 4 s back =================

        private void Rule(float t)
        {
            bool first = t < B0 + 3.2f;
            Clip clip = first ? bKill : bNear;
            float lt = t - (first ? B0 : B0 + 3.2f);
            float resetAt = first ? 2.85f : 1.08f; // the moment the timer refills
            string label = first ? "KILL!" : "NEAR MISS!";

            DangerBand("b_band", 980f, 70f, -6f, t * 80f, 0.5f);
            // Centre: the gameplay.
            float enter = first ? EaseOutCubic(Inv(0f, 0.25f, lt)) : 1f;
            Panel("b_game", clip, lt, new Vector2(960, 520 + 60 * (1 - enter)), 900f, -2f);

            // Left: the timer, magnified, and DANGER while it runs low.
            bool low = lt < resetAt;
            float shake = low && lt > resetAt - 1.2f ? Mathf.Sin(lt * 70f) * 4f : 0f;
            Panel("b_timer", clip, lt, new Vector2(330 + shake, 470), 190f, 4f, crop: TimerHud, accent: Pink);
            if (low && lt > resetAt - 1.4f)
            {
                float blink = Mathf.Repeat(lt * 4f, 1f) < 0.6f ? 1f : 0.35f;
                WarningSign("b_warn", new Vector2(150, 300), 62f, blink);
                var s = TrailerCanvas.Style("HiKR", 76f, Pink);
                s.italic = true;
                s.outline = 0.18f;
                c.Text("b_danger", "DANGER!", s, new Vector2(390, 300), 4f, blink);
            }
            // Right: the refill.
            if (!low)
            {
                float k = lt - resetAt;
                float pop = 1f + 0.35f * (1f - EaseOutBack(k / 0.3f));
                float fade = 1f - Inv(1.6f, 2f, k);
                Burst("b_burst", new Vector2(1590, 450), 250f * EaseOutCubic(k / 0.25f), fade * (1f - Inv(0.1f, 0.4f, k)));
                var s = TrailerCanvas.Style("HiKR", 210f, White);
                s.italic = true;
                s.outline = 0.2f;
                s.outlineColor = Pink;
                s.shadow = 1f;
                c.Text("b_refill", "4.00", s, new Vector2(1590, 450), -4f, fade, pop);
                var l = TrailerCanvas.Style("HiKR", 68f, White);
                l.italic = true;
                l.outline = 0.28f;
                l.outlineColor = Pink;
                l.shadow = 1f;
                c.Text("b_label", label, l, new Vector2(1600, 640), -4f, fade * EaseOutCubic(Inv(0.15f, 0.35f, k)));
            }
            if (!first && lt < 0.06f)
                Flash("b_cut", 0.6f * (1f - lt / 0.06f));
        }

        // ================= 10–17.7 s: action montage =================

        private void Montage(float t)
        {
            float b = (t - C0) / Beat;
            if (b < 3) Shot_Lane(t - C0);
            else if (b < 7) Shot_JumpSlide(t - (C0 + 3 * Beat));
            else if (b < 10) Shot_Stomp(t - (C0 + 7 * Beat));
            else if (b < 13) Shot_Homing(t - (C0 + 10 * Beat));
            else Shot_Chain(t - (C0 + 13 * Beat));
            if (b < 3 && t - C0 < 0.08f) Flash("c_flash", 0.8f * (1f - (t - C0) / 0.08f));
        }

        private void Shot_Lane(float lt)
        {
            Panel("c_game", cLane, lt, new Vector2(620, 540), 900f, 3f);
            float[] kills = { 0.38f, 0.87f };
            for (int i = 0; i < kills.Length; i++)
            {
                float k = lt - kills[i];
                if (k < 0f || k > 0.45f)
                    continue;
                float grow = EaseOutQuart(k / 0.12f), fade = 1f - Inv(0.2f, 0.45f, k);
                Vector2 a = new Vector2(1080 + i * 60, 880 - i * 120), b = new Vector2(1860, 160 + i * 140);
                Slash("c_blade" + i, a, Vector2.Lerp(a, b, grow), fade, 46f);
            }
            SpeedLinesSide("c_lines", new Rect(1100, 0, 820, 1080), lt, Pink, 0.35f);
        }

        private void Shot_JumpSlide(float lt)
        {
            Panel("c_game", cJumpSlide, lt, new Vector2(1300, 540), 900f, -3f);
            float jump = lt - 0.25f, slide = lt - 1.22f;
            Arrow("c_up", new Vector2(450, 360), 0f, jump >= 0f && jump < 0.6f ? 1f : 0.25f, jump >= 0f ? 1f + 0.25f * (1f - EaseOutCubic(jump / 0.2f)) : 1f);
            Arrow("c_down", new Vector2(450, 720), 180f, slide >= 0f && slide < 0.6f ? 1f : 0.25f, slide >= 0f ? 1f + 0.25f * (1f - EaseOutCubic(slide / 0.2f)) : 1f);
        }

        private void Shot_Stomp(float lt)
        {
            float hit = lt - 0.28f;
            if (hit >= 0f)
                RadialLines("c_radial", new Vector2(960, 560), 220f + 900f * EaseOutCubic(hit / 0.35f), 64, White, 0.55f * (1f - Inv(0.2f, 0.7f, hit)), 1);
            float shake = hit >= 0f && hit < 0.25f ? Mathf.Sin(hit * 90f) * 10f * (1f - hit / 0.25f) : 0f;
            Panel("c_game", cStomp, lt, new Vector2(960 + shake, 540), 900f, 0f);
        }

        private void Shot_Homing(float lt)
        {
            RadialLines("c_speed", new Vector2(960, 540), 300f, 90, Pink, 0.45f, 7, lt * 3f);
            Panel("c_game", cHoming, lt, new Vector2(960, 540), 900f, 2f, 1f + 0.03f * lt);
        }

        private void Shot_Chain(float lt)
        {
            RadialLines("c_speed", new Vector2(760, 540), 280f, 110, HotPink, 0.5f, 11, lt * 4f);
            Panel("c_game", cChain, lt, new Vector2(760, 540), 900f, -2f, 1.02f);
            Panel("c_combo", cChain, lt, new Vector2(1450, 600), 360f, 5f, crop: ComboHud, accent: Pink);
        }

        // ================= 17.7–23.7 s: Reaper Rush =================

        private void Rush(float t)
        {
            float lt = t - D0;
            float pick = lt - 1.28f;
            bool on = pick >= 0f;
            float speed = on ? 2.6f : 0.6f;
            SpeedLinesSide("d_left", new Rect(0, 0, 600, 1080), lt * speed, on ? Pink : StripeDark, on ? 0.8f : 0.4f);
            SpeedLinesSide("d_right", new Rect(1320, 0, 600, 1080), lt * speed + 3.1f, on ? Pink : StripeDark, on ? 0.8f : 0.4f);
            if (on)
                DiagonalStreaks("d_streaks", lt, 0.6f);
            float zoom = on ? 1f + 0.12f * (1f - EaseOutCubic(pick / 0.45f)) : 1f;
            Panel("d_game", dRush, lt, new Vector2(960, 540), 900f, 0f, zoom);
            if (on)
            {
                Flash("d_flash", 0.9f * (1f - Inv(0f, 0.18f, pick)));
                float a = EaseOutCubic(pick / 0.15f) * (1f - Inv(2.4f, 2.8f, pick));
                var s = TrailerCanvas.Style("HiKR", 150f, White);
                s.italic = true;
                s.outline = 0.22f;
                s.outlineColor = Pink;
                s.shadow = 1.2f;
                s.spacing = 6f;
                float slam = 1f + 0.6f * (1f - EaseOutQuart(pick / 0.2f));
                c.Text("d_title", "REAPER RUSH", s, new Vector2(960, 880), -6f, a, slam);
            }
        }

        // ================= 23.7–36.6 s: three areas =================

        private void Areas(float t)
        {
            float span = 10 * Beat;
            int area = Mathf.Min(2, (int)((t - E0) / span));
            float lt = t - (E0 + area * span);
            switch (area)
            {
                case 0:
                    AreaShot("e0", eRail, lt, Purple, Pink, "SOUL", "RAILWAY", false);
                    break;
                case 1:
                    AreaShot("e1", eCathedral, lt, Crimson, new Color(0.95f, 0.45f, 0.6f), "BROKEN", "CATHEDRAL", true);
                    break;
                default:
                    AreaShot("e2", eClock, lt, Orange, Gold, "CLOCKWORK", "ABYSS", false);
                    break;
            }
            // Between areas: a black diagonal sheet sweeps across with a stripe.
            float toNext = (E0 + (area + 1) * span) - t;
            if (area < 2 && toNext < 0.22f)
                Wipe("e_wipe", 1f - toNext / 0.22f, true);
            if (area > 0 && lt < 0.22f)
                Wipe("e_wipe", lt / 0.22f, false);
        }

        private void AreaShot(string id, Clip clip, float lt, Color accent, Color light, string line1, string line2, bool gameLeft)
        {
            float gx = gameLeft ? 600f : 1320f, tx = gameLeft ? 1350f : 560f;
            // Backdrop silhouettes in the area's colour.
            if (id == "e0") RailSilhouette(id + "_sil", lt, accent);
            else if (id == "e1") CathedralSilhouette(id + "_sil", lt, accent);
            else GearSilhouette(id + "_sil", lt, accent);
            DangerBand(id + "_band", 1000f, 56f, -5f, lt * 70f, 0.45f, accent);
            Panel(id + "_game", clip, lt, new Vector2(gx, 540), 900f, gameLeft ? 3f : -3f, accent: accent);
            float a = EaseOutCubic(Inv(0.15f, 0.45f, lt));
            float slide = (1f - a) * (gameLeft ? 80f : -80f);
            var s1 = TrailerCanvas.Style("HiKR", 120f, White);
            s1.italic = true;
            s1.outline = 0.2f;
            s1.shadow = 1f;
            s1.spacing = 4f;
            var s2 = s1;
            s2.color = light;
            s2.outlineColor = Black;
            c.Text(id + "_t1", line1, s1, new Vector2(tx + slide, 440), 4f, a);
            c.Text(id + "_t2", line2, s2, new Vector2(tx + slide * 1.4f, 570), 4f, Mathf.Clamp01(a * 1.2f - 0.1f));
            c.Poly(id + "_rule").Add(Band(new Vector2(tx - 330 + slide, 650), new Vector2(tx - 330 + slide + 660 * a, 618), 10f), accent);
        }

        // ================= 36.6–43.4 s: weapon skins =================

        private void Skins(float t)
        {
            float lt = t - F0;
            Clip[] clips = { fStar, fCyber, fEclipse };
            string[] names = { "STARLIGHT", "CYBER DEATH", "ECLIPSE" };
            Color[] tones = { Gold, Cyber, Void };
            float[] x = { 420f, 960f, 1500f };
            float[] tilt = { 4f, -3f, 5f };
            int active = Mathf.Clamp((int)((lt - Beat) / (5 * Beat)), 0, 2);
            float activeStart = Beat + active * 5 * Beat;
            DangerBand("f_band", 120f, 60f, -4f, lt * 60f, 0.35f);
            for (int i = 0; i < 3; i++)
            {
                if (i == active) continue;
                SkinPanel(i, clips[i], names[i], tones[i], x[i], tilt[i], lt, false, 0f);
            }
            // The active one last: on top, bigger, playing.
            SkinPanel(active, clips[active], names[active], tones[active], x[active], tilt[active], lt, true, lt - activeStart);
        }

        private void SkinPanel(int i, Clip clip, string name, Color tone, float x, float tilt, float lt, bool active, float local)
        {
            float enter = EaseOutCubic(Inv(i * 0.08f, i * 0.08f + 0.3f, lt));
            float y = 520f + (1f - enter) * 700f;
            float grow = active ? 1f + 0.1f * EaseOutCubic(local / 0.25f) : 1f;
            float clipTime = active ? Mathf.Max(0f, local) : 0f;
            Panel("f_game" + i, clip, clipTime, new Vector2(x, y), 800f, tilt, grow, active ? 0f : 0.62f, accent: active ? tone : StripeDark);
            var s = TrailerCanvas.Style("HiKR", active ? 64f : 46f, active ? tone : new Color(0.6f, 0.55f, 0.65f));
            s.italic = true;
            s.outline = 0.22f;
            s.shadow = active ? 1f : 0f;
            c.Text("f_name" + i, name, s, new Vector2(x, y + 470f * grow), tilt, enter);
            if (active && local >= 0f && local < 0.1f)
                Flash("f_flash", 0.5f * (1f - local / 0.1f));
        }

        // ================= 43.4–48.6 s: climax =================

        private void Climax(float t)
        {
            float cut = 1.5f * Beat;
            int i = Mathf.Min(g.Length - 1, (int)((t - G0) / cut));
            float lt = t - (G0 + i * cut);
            RadialLines("g_speed", new Vector2(960, 540), 320f, 120, i % 2 == 0 ? Pink : White, 0.35f, 13 + i, (t - G0) * 5f);
            float tilt = i % 2 == 0 ? -3f : 3f;
            Panel("g_game", g[i], lt, new Vector2(960, 540), 900f, tilt, 1.02f);
            Panel("g_timer", g[i], lt, new Vector2(330, 420), 170f, 5f, crop: TimerHud, accent: Pink);
            // The combo badge only shows while a combo runs (not in the Core cuts).
            if (g[i].file != "Core")
                Panel("g_combo", g[i], lt, new Vector2(1600, 640), 330f, -5f, crop: ComboHud, accent: Pink);
            if (lt < 0.05f)
                Flash("g_flash", 0.7f * (1f - lt / 0.05f));
        }

        // ================= 48.6–52 s: result and ranking =================

        private void Results(float t)
        {
            float lt = t - H0;
            c.Poly("h_line").Add(Band(new Vector2(-50, 1000), new Vector2(1970, 80), 16f), new Color(Pink.r, Pink.g, Pink.b, 0.55f));
            float a = EaseOutCubic(Inv(0f, 0.3f, lt));
            Panel("h_result", hResult, Mathf.Min(lt, 1.0f), new Vector2(560 - 700 * (1 - a), 470), 620f, -4f, crop: ResultCard);
            float b = EaseOutCubic(Inv(2 * Beat, 2 * Beat + 0.3f, lt));
            if (lt >= 2 * Beat)
                Panel("h_rank", hRanking, 0f, new Vector2(1370 + 800 * (1 - b), 500), 680f, 3f, crop: RankingCard);
            // The call to action, once the ranking has landed (2026-11-28 request).
            float cta = EaseOutCubic(Inv(2 * Beat + 0.3f, 2 * Beat + 0.65f, lt));
            if (cta > 0f)
            {
                var s = TrailerCanvas.Style("RedSpirit", 72f, White);
                s.outline = 0.22f;
                s.shadow = 1f;
                c.Text("h_cta", "<color=#FF4FA8>더 높은 기록</color>에 도전해보세요!", s,
                    new Vector2(960, 975 + 30 * (1 - cta)), 0f, cta, 0.92f + 0.08f * cta);
            }
        }

        // ================= 52–57 s: the scythe cuts the screen open =================

        private void Ending(float t)
        {
            float lt = t - I0;
            Vector2 a0 = new Vector2(-120, -70), a1 = new Vector2(2040, 1150);
            Vector2 dir = (a1 - a0).normalized;
            Vector2 normal = new Vector2(dir.y, -dir.x); // toward the upper-right half
            float open = EaseOutQuart(Inv(0.37f, 0.95f, lt));
            // The key art waits behind.
            if (lt >= 0.37f)
            {
                float z = 1.05f - 0.05f * EaseOutCubic(Inv(0.37f, 0.9f, lt));
                Texture2D art = src.Still("Assets/Trailer/Art/MainIllustration_16x9.png");
                c.Texture("i_art", art, new Vector2(960, 540), new Vector2(1920, 1920f * art.height / art.width), 0f, null, null, z);
            }
            // The two black halves part along the cut.
            if (open < 1f)
            {
                Vector2 up = (-dir * 520f + normal * 760f) * open;
                Vector2 down = (dir * 520f - normal * 760f) * open;
                Vector2 far = normal * 4000f;
                var upper = new[] { a0 - dir * 2000 + up, a1 + dir * 2000 + up, a1 + dir * 2000 + far + up, a0 - dir * 2000 + far + up };
                var lower = new[] { a0 - dir * 2000 + down, a1 + dir * 2000 + down, a1 + dir * 2000 - far + down, a0 - dir * 2000 - far + down };
                c.Poly("i_halves").Add(upper, Black).Add(lower, Black);
                // Torn pink edges.
                if (lt >= 0.37f)
                {
                    float e = 1f - Inv(0.5f, 0.95f, lt);
                    c.Poly("i_edges")
                        .Add(Band(a0 - dir * 2000 + up, a1 + dir * 2000 + up, 6f), new Color(Pink.r, Pink.g, Pink.b, e))
                        .Add(Band(a0 - dir * 2000 + down, a1 + dir * 2000 + down, 6f), new Color(Pink.r, Pink.g, Pink.b, e));
                }
            }
            // The slash itself.
            if (lt >= 0.15f && lt < 0.6f)
            {
                float k = EaseOutQuart(Inv(0.15f, 0.35f, lt));
                Slash("i_slash", a0, Vector2.Lerp(a0, a1, k), 1f - Inv(0.37f, 0.6f, lt), 70f);
                if (lt < 0.42f)
                    Flash("i_flash", 0.35f * Inv(0.3f, 0.37f, lt) * (1f - Inv(0.37f, 0.42f, lt)));
            }
            // The logo.
            if (lt >= 0.75f)
            {
                float k = Inv(0.75f, 1.25f, lt);
                float s = k < 0.6f ? Mathf.Lerp(0.8f, 1.05f, EaseOutCubic(k / 0.6f)) : Mathf.Lerp(1.05f, 1f, EaseInOut((k - 0.6f) / 0.4f));
                Texture2D logo = src.Still("Assets/Art/2D/deadlinetitle.png");
                c.Texture("i_logo", logo, new Vector2(1490, 450), new Vector2(640, 640), 0f, new Color(1, 1, 1, EaseOutCubic(k / 0.5f)), null, s);
            }
        }

        // ================= building blocks =================

        // A framed gameplay panel: shadow, pink accent, black and white border.
        private void Panel(string id, Clip clip, float lt, Vector2 center, float height, float degrees, float scale = 1f,
            float dim = 0f, Rect? crop = null, Color? accent = null)
        {
            Rect uv = crop ?? new Rect(0f, 0f, 1f, 1f);
            float aspect = uv.width * 1080f / (uv.height * 1920f);
            Vector2 size = new Vector2(height * aspect, height) * scale;
            float border = Mathf.Clamp(height * 0.014f, 6f, 14f) * scale;
            Vector2 outer = size + Vector2.one * (2f * border + 8f);
            Color accentColor = accent ?? Pink;
            c.Poly(id + "_frame")
                .Rect(center + new Vector2(20f, 22f) * scale, outer, degrees, new Color(0f, 0f, 0f, 0.7f))
                .Rect(center + new Vector2(-18f, 16f) * scale, outer, degrees, accentColor)
                .Rect(center, outer, degrees, Black)
                .Rect(center, size + Vector2.one * (2f * border), degrees, White);
            float lum = 1f - dim;
            c.Texture(id, src.Frame(id, clip, lt), center, size, degrees, new Color(lum, lum, lum, 1f), uv);
        }

        private void Flash(string id, float alpha)
        {
            if (alpha <= 0.001f) return;
            c.Poly(id).Add(Quad(-10, -10, 1930, 1090), new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)));
        }

        // A slash: soft pink glow, hot pink blade, white core.
        private void Slash(string id, Vector2 a, Vector2 b, float alpha, float width = 56f)
        {
            if (alpha <= 0.001f || (b - a).sqrMagnitude < 1f) return;
            Color glow = new Color(Pink.r, Pink.g, Pink.b, 0f), glowIn = new Color(Pink.r, Pink.g, Pink.b, 0.55f * alpha);
            Vector2 n = new Vector2(-(b - a).y, (b - a).x).normalized;
            float gw = width * 0.95f;
            c.Poly(id)
                .Add(new[] { a + n * gw, b + n * gw, b, a }, new[] { glow, glow, glowIn, glowIn })
                .Add(new[] { a, b, b - n * gw, a - n * gw }, new[] { glowIn, glowIn, glow, glow })
                .Add(Blade(a, b, width), new Color(HotPink.r, HotPink.g, HotPink.b, alpha))
                .Add(Blade(a, b, width * 0.32f), new Color(1f, 0.95f, 0.98f, alpha));
        }

        // DANGER stripe: a band of diagonal stripes, scrolling.
        private void DangerBand(string id, float y, float height, float degrees, float scroll, float alpha, Color? tone = null)
        {
            Color stripe = tone.HasValue ? Color.Lerp(tone.Value, Black, 0.55f) : StripeDark;
            stripe.a = alpha;
            Color baseColor = new Color(0f, 0f, 0f, alpha);
            var p = c.Poly(id);
            Vector2 center = new Vector2(960, y);
            p.Add(Rect(center, new Vector2(2400, height), degrees), baseColor);
            float step = height * 1.4f;
            float offset = Mathf.Repeat(scroll, step);
            for (float x = -1300f - step + offset; x < 1300f; x += step)
            {
                // A parallelogram stripe, in band space, then turned with the band.
                Vector2[] q =
                {
                    new Vector2(x, -height * 0.5f), new Vector2(x + step * 0.5f, -height * 0.5f),
                    new Vector2(x + step * 0.5f - height * 0.6f, height * 0.5f), new Vector2(x - height * 0.6f, height * 0.5f)
                };
                for (int i = 0; i < 4; i++)
                    q[i] = center + Rotate(q[i], degrees);
                p.Add(q, stripe);
            }
            var s = TrailerCanvas.Style("HiKR", height * 0.62f, new Color(1f, 1f, 1f, 0.22f * alpha / 0.5f));
            s.italic = true;
            s.align = TextAlignmentOptions.Left;
            c.Text(id + "_label", "DANGER!", s, center + Rotate(new Vector2(-640f, 2f), degrees), degrees, 1f, 1f, new Vector2(700f, height));
        }

        private void WarningSign(string id, Vector2 center, float size, float alpha)
        {
            Vector2[] tri = { center + new Vector2(0, -size), center + new Vector2(size * 1.1f, size * 0.75f), center + new Vector2(-size * 1.1f, size * 0.75f) };
            Vector2[] inner = { center + new Vector2(0, -size * 0.62f), center + new Vector2(size * 0.78f, size * 0.55f), center + new Vector2(-size * 0.78f, size * 0.55f) };
            c.Poly(id).Add(tri, new Color(0f, 0f, 0f, alpha)).Add(Scale(tri, center, 0.86f), new Color(1f, 0.85f, 0.2f, alpha)).Add(inner, new Color(1f, 0.85f, 0.2f, alpha));
            var s = TrailerCanvas.Style("HiKR", size * 1.1f, new Color(0f, 0f, 0f, alpha));
            c.Text(id + "_mark", "!", s, center + new Vector2(0, size * 0.12f), 0f, 1f);
        }

        private static Vector2[] Scale(Vector2[] pts, Vector2 about, float k)
        {
            var r = new Vector2[pts.Length];
            for (int i = 0; i < pts.Length; i++) r[i] = about + (pts[i] - about) * k;
            return r;
        }

        private void Arrow(string id, Vector2 center, float degrees, float alpha, float scale)
        {
            float s = 120f * scale;
            Vector2[] head = { new Vector2(0, -s), new Vector2(s * 0.95f, -s * 0.05f), new Vector2(-s * 0.95f, -s * 0.05f) };
            Vector2[] shaft = Quad(-s * 0.36f, -s * 0.1f, s * 0.36f, s * 0.95f);
            for (int i = 0; i < 3; i++) head[i] = center + Rotate(head[i], degrees);
            for (int i = 0; i < 4; i++) shaft[i] = center + Rotate(shaft[i], degrees);
            Vector2 sh = new Vector2(10, 12);
            c.Poly(id)
                .Add(Offset(head, sh), new Color(0, 0, 0, 0.7f * alpha)).Add(Offset(shaft, sh), new Color(0, 0, 0, 0.7f * alpha))
                .Add(Offset(head, new Vector2(-8, 6)), new Color(Pink.r, Pink.g, Pink.b, alpha)).Add(Offset(shaft, new Vector2(-8, 6)), new Color(Pink.r, Pink.g, Pink.b, alpha))
                .Add(head, new Color(1, 1, 1, alpha)).Add(shaft, new Color(1, 1, 1, alpha));
        }

        private static Vector2[] Offset(Vector2[] pts, Vector2 by)
        {
            var r = new Vector2[pts.Length];
            for (int i = 0; i < pts.Length; i++) r[i] = pts[i] + by;
            return r;
        }

        // Thin rays from the edge toward a centre (manga speed lines / impact).
        private void RadialLines(string id, Vector2 center, float innerRadius, int count, Color color, float alpha, int seed, float spin = 0f)
        {
            if (alpha <= 0.001f) return;
            var p = c.Poly(id);
            System.Random r = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                float ang = (i + (float)r.NextDouble() * 0.8f) / count * Mathf.PI * 2f + spin * 0.05f;
                float inner = innerRadius * (0.9f + (float)r.NextDouble() * 0.5f);
                float flicker = Mathf.Repeat(spin * 0.7f + (float)r.NextDouble(), 1f) < 0.75f ? 1f : 0.3f;
                float w = 2f + (float)r.NextDouble() * 9f;
                Vector2 d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 n = new Vector2(-d.y, d.x);
                Vector2 tip = center + d * inner, end = center + d * 1500f;
                p.Add(new[] { tip, end + n * w, end - n * w }, new Color(color.r, color.g, color.b, alpha * flicker));
            }
        }

        // Horizontal speed lines streaming left inside a region.
        private void SpeedLinesSide(string id, Rect area, float time, Color color, float alpha)
        {
            var p = c.Poly(id);
            System.Random r = new System.Random(id.GetHashCode());
            for (int i = 0; i < 26; i++)
            {
                float y = area.y + (float)r.NextDouble() * area.height;
                float len = 120f + (float)r.NextDouble() * 380f;
                float v = 900f + (float)r.NextDouble() * 1400f;
                float x = area.xMax - Mathf.Repeat(time * v + (float)r.NextDouble() * 2000f, area.width + len);
                float th = 2f + (float)r.NextDouble() * 5f;
                Color col = new Color(color.r, color.g, color.b, alpha * (0.4f + 0.6f * (float)r.NextDouble()));
                Color tail = new Color(color.r, color.g, color.b, 0f);
                p.Add(new[] { new Vector2(x, y - th), new Vector2(x + len, y - th * 0.2f), new Vector2(x + len, y + th * 0.2f), new Vector2(x, y + th) },
                    new[] { col, tail, tail, col });
            }
        }

        private void DiagonalStreaks(string id, float time, float alpha)
        {
            var p = c.Poly(id);
            System.Random r = new System.Random(99);
            for (int i = 0; i < 9; i++)
            {
                float speed = 1800f + (float)r.NextDouble() * 1200f;
                float u = Mathf.Repeat(time * speed + (float)r.NextDouble() * 3000f, 3200f) - 600f;
                Vector2 a = new Vector2(u, 1140f), b = new Vector2(u + 500f, -60f);
                float side = (float)r.NextDouble() < 0.5f ? 0f : 1320f;
                p.Add(Band(a + new Vector2(side - 960f, 0f), b + new Vector2(side - 960f, 0f), 4f + (float)r.NextDouble() * 8f),
                    new Color(1f, 1f, 1f, alpha * 0.7f));
            }
        }

        private void Burst(string id, Vector2 center, float radius, float alpha)
        {
            if (alpha <= 0.001f || radius < 1f) return;
            var pts = new List<Vector2>();
            for (int i = 0; i < 24; i++)
            {
                float ang = i / 24f * Mathf.PI * 2f;
                float r = radius * (i % 2 == 0 ? 1f : 0.62f);
                pts.Add(center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r);
            }
            c.Poly(id).Add(pts, new Color(Pink.r, Pink.g, Pink.b, alpha * 0.9f));
        }

        // A sheet sweeping across diagonally (in: covers, out: uncovers).
        private void Wipe(string id, float k, bool covering)
        {
            float e = EaseInOut(k);
            float x = covering ? Mathf.Lerp(-2600f, 0f, e) : Mathf.Lerp(0f, 2600f, e);
            Vector2[] sheet = { new Vector2(x - 300, -20), new Vector2(x + 2300, -20), new Vector2(x + 1960, 1100), new Vector2(x - 640, 1100) };
            c.Poly(id).Add(sheet, Black)
                .Add(Band(new Vector2(x + 2300, -20), new Vector2(x + 1960, 1100), 26f), Pink)
                .Add(Band(new Vector2(x - 300, -20), new Vector2(x - 640, 1100), 26f), Pink);
        }

        // ---------------- area silhouettes ----------------

        private void RailSilhouette(string id, float lt, Color accent)
        {
            var p = c.Poly(id);
            Color line = new Color(accent.r, accent.g, accent.b, 0.35f);
            // Rails converging to a vanishing point on the left half.
            Vector2 vp = new Vector2(560, 360);
            for (int i = -3; i <= 3; i++)
                p.Add(Band(vp, new Vector2(560 + i * 260, 1100), 3f + Mathf.Abs(i)), line);
            for (int k = 0; k < 9; k++)
            {
                float u = Mathf.Repeat(k / 9f + lt * 0.9f, 1f);
                float y = Mathf.Lerp(370, 1100, u * u);
                float half = Mathf.Lerp(10, 820, u * u);
                p.Add(Band(new Vector2(560 - half, y), new Vector2(560 + half, y), 2f + 6f * u * u), new Color(accent.r, accent.g, accent.b, 0.2f));
            }
            // A clock face high up.
            Ring(p, new Vector2(300, 190), 95f, 112f, new Color(accent.r, accent.g, accent.b, 0.4f));
            p.Add(Band(new Vector2(300, 190), new Vector2(300, 120), 6f), new Color(accent.r, accent.g, accent.b, 0.45f));
            p.Add(Band(new Vector2(300, 190), new Vector2(300 + 55f * Mathf.Cos(lt * 2f), 190 + 55f * Mathf.Sin(lt * 2f)), 6f), new Color(accent.r, accent.g, accent.b, 0.45f));
        }

        private void CathedralSilhouette(string id, float lt, Color accent)
        {
            var p = c.Poly(id);
            Color col = new Color(accent.r, accent.g, accent.b, 0.3f);
            // Gothic arches and spires on the right half.
            for (int i = 0; i < 3; i++)
            {
                float x = 1150 + i * 270, w = 200 - i * 20, top = 300 + i * 60;
                p.Add(new[] { new Vector2(x - w * 0.5f, 1100), new Vector2(x - w * 0.5f, top + 140), new Vector2(x, top), new Vector2(x + w * 0.5f, top + 140), new Vector2(x + w * 0.5f, 1100) }, col);
                p.Add(new[] { new Vector2(x - w * 0.32f, 1100), new Vector2(x - w * 0.32f, top + 180), new Vector2(x, top + 70), new Vector2(x + w * 0.32f, top + 180), new Vector2(x + w * 0.32f, 1100) }, Black);
                p.Add(new[] { new Vector2(x - 18, top + 10), new Vector2(x, top - 160), new Vector2(x + 18, top + 10) }, col);
            }
            // A stained-glass rose.
            Vector2 rose = new Vector2(1500, 230);
            float spin = lt * 10f;
            for (int i = 0; i < 12; i++)
            {
                float a0 = (i / 12f) * 360f + spin, a1 = a0 + 26f;
                Color glass = Color.Lerp(accent, i % 3 == 0 ? Gold : i % 3 == 1 ? Purple : HotPink, 0.45f);
                glass.a = 0.5f;
                p.Add(new[] { rose, rose + Rotate(new Vector2(150, 0), a0), rose + Rotate(new Vector2(150, 0), a1) }, glass);
            }
            Ring(p, rose, 150f, 168f, col);
        }

        private void GearSilhouette(string id, float lt, Color accent)
        {
            var p = c.Poly(id);
            Gear(p, new Vector2(330, 260), 220f, 16, lt * 25f, new Color(accent.r, accent.g, accent.b, 0.33f));
            Gear(p, new Vector2(640, 820), 150f, 12, -lt * 36f, new Color(accent.r, accent.g, accent.b, 0.25f));
            Gear(p, new Vector2(120, 760), 100f, 10, lt * 50f, new Color(Gold.r, Gold.g, Gold.b, 0.22f));
        }

        private static void Ring(TrailerCanvas.PolyBuilder p, Vector2 center, float inner, float outer, Color color)
        {
            const int n = 48;
            for (int i = 0; i < n; i++)
            {
                float a0 = i / (float)n * Mathf.PI * 2f, a1 = (i + 1) / (float)n * Mathf.PI * 2f;
                Vector2 d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)), d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                p.Add(new[] { center + d0 * inner, center + d0 * outer, center + d1 * outer, center + d1 * inner }, color);
            }
        }

        private static void Gear(TrailerCanvas.PolyBuilder p, Vector2 center, float radius, int teeth, float degrees, Color color)
        {
            Ring(p, center, radius * 0.45f, radius * 0.82f, color);
            for (int i = 0; i < teeth; i++)
            {
                float a = i / (float)teeth * 360f + degrees;
                Vector2[] tooth = { new Vector2(radius * 0.78f, -radius * 0.09f), new Vector2(radius, -radius * 0.06f), new Vector2(radius, radius * 0.06f), new Vector2(radius * 0.78f, radius * 0.09f) };
                for (int k = 0; k < 4; k++) tooth[k] = center + Rotate(tooth[k], a);
                p.Add(tooth, color);
            }
            Ring(p, center, radius * 0.16f, radius * 0.26f, color);
        }
    }
}
