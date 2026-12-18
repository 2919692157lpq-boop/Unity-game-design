using System;

namespace PetShop
{
    public enum CatCareZone { Back, Left, Right }
    public enum CatCareStep { Brush, Wet, Lather, Rinse, Dry, Complete }

    public sealed class CatCareOrder
    {
        public const string PatientName = "芝麻";
        public const int Price = 45;
        private const int ZoneCount = 3;
        private readonly float[,] work = new float[(int)CatCareStep.Complete, ZoneCount];
        internal CatHandlingMood Mood { get; } = new CatHandlingMood();

        public bool Active { get; private set; }
        public bool Paid { get; private set; }
        public bool Ready => Active && Step == CatCareStep.Complete;
        public int Income => Paid ? Price : 0;
        public CatCareStep Step { get; private set; }
        public float Tension => Mood.Tension;
        public bool Warning => Mood.Warning;
        public bool NeedsBreak => Mood.NeedsBreak;
        public bool Hissing => Mood.Hissing;
        public float HissRemaining => Mood.HissRemaining;
        public int HissCount => Mood.HissCount;
        public float Progress(CatCareZone zone, CatCareStep step) =>
            step == CatCareStep.Complete ? 1f : work[(int)step,(int)zone];

        public static string StepName(CatCareStep step) => step switch
        {
            CatCareStep.Brush => "梳开浮毛", CatCareStep.Wet => "打湿", CatCareStep.Lather => "搓泡",
            CatCareStep.Rinse => "冲净", CatCareStep.Dry => "低风吹干", _ => "已完成"
        };

        public static string ZoneName(CatCareZone zone) =>
            zone == CatCareZone.Back ? "背部" : zone == CatCareZone.Left ? "左侧" : "右侧";

        internal bool TryAccept()
        {
            if (Paid || Active) return false;
            Active = true;
            return true;
        }

        internal void LoadReceipt(bool paid)
        {
            Paid = paid;
            Active = false;
            Step = paid ? CatCareStep.Complete : CatCareStep.Brush;
        }

        internal bool TryDeliver(out string reason)
        {
            if (!Ready)
            {
                reason = Paid ? "芝麻已被主人接回，这笔洗护费已入账。" :
                    Active ? $"芝麻还需要{StepName(Step)}，请回洗护台继续。" : "请先在柜台接下芝麻的洗护单。";
                return false;
            }
            Paid = true;
            Active = false;
            reason = $"芝麻回家了，短毛猫护理费 ¥{Price} 已入账。";
            return true;
        }

        internal void Reset()
        {
            Array.Clear(work, 0, work.Length);
            Step = CatCareStep.Brush;
            Active = Paid = false;
            Mood.Reset();
        }

        // Stroke length is measured in the 1280-wide virtual work area, while
        // liquids and the dryer accumulate only for time spent over a body region.
        internal bool Tick(CatCareZone? contact, float strokeLength, float dt)
        {
            if (!Active || dt <= 0f) return false;
            dt = Math.Min(dt, .15f);
            bool resting = !contact.HasValue || Ready;
            Mood.Advance(dt, resting);
            if (resting || !Mood.Touch(dt * (Step == CatCareStep.Wet || Step == CatCareStep.Rinse ? .22f : .175f))) return false;

            int step = (int)Step, zone = (int)contact.Value;
            if (work[step,zone] >= 1f) return false;
            float amount = Step switch
            {
                CatCareStep.Brush => Math.Min(strokeLength, 600f * dt) / 135f,
                CatCareStep.Lather => Math.Min(strokeLength, 600f * dt) / 95f,
                CatCareStep.Wet => dt / 1.05f,
                CatCareStep.Rinse => dt / 1.30f,
                _ => dt / 1.60f
            };
            if (amount <= 0f) return false;
            float fraction = work[step,zone] + amount;
            // A whole timed application can end a few float ULPs below one.
            work[step,zone] = fraction >= .99999f ? 1f : fraction;
            for (int i = 0; i < ZoneCount; i++)
                if (work[step,i] < 1f) return true;
            Step++;
            return true;
        }
    }
}
