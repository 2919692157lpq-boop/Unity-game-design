using System;
using System.Collections.Generic;

namespace PetShop
{
    public enum CareZone
    {
        Head,
        Chest,
        Back,
        FrontLegs,
        HindLegs,
        Tail
    }

    public enum CareTool
    {
        Wet,
        Soap,
        Rinse,
        Dry,
        Lice
    }

    [Flags]
    public enum PetStyle
    {
        None = 0,
        Bandana = 1,
        Bow = 2,
        ChestTrim = 4
    }

    public struct ZoneCare
    {
        public float Wetted { get; internal set; }
        public float Scrubbed { get; internal set; }
        public float Rinsed { get; internal set; }
        public float Dryness { get; internal set; }

        public float Wetness => Wetted * (1f - Dryness);
        public float Foam => Scrubbed * (1f - Rinsed);
        public float Dirt => 1f - Rinsed;
        public bool Complete => Dryness >= 1f;
    }

    public sealed class ShopDog
    {
        internal ShopDog(string name, string trait, string coat, bool isCalm)
        {
            Name = name;
            Trait = trait;
            Coat = coat;
            IsCalm = isCalm;
        }

        public string Name { get; }
        public string Trait { get; }
        public string Coat { get; }
        public bool IsCalm { get; }
        public PetStyle Style { get; internal set; }
        public bool Sold { get; internal set; }
    }

    public sealed class PetShopState
    {
        public const int InitialBalance = 0;
        public const int ServiceFee = 35;
        public const int SalePrice = 120;
        public const string BuyerPreference = "希望找一只安静亲人的金毛，戴暖色方巾。";

        private const PetStyle AvailableStyles = PetStyle.Bandana | PetStyle.Bow | PetStyle.ChestTrim;

        private static readonly string[] ZoneNames = { "头部", "胸口", "背部", "前腿", "后腿", "尾巴" };

        public static IReadOnlyList<CareZone> AllZones { get; } = Array.AsReadOnly(new[]
        {
            CareZone.Head, CareZone.Chest, CareZone.Back,
            CareZone.FrontLegs, CareZone.HindLegs, CareZone.Tail
        });

        public static IReadOnlyList<CareZone> LiceZones { get; } = Array.AsReadOnly(new[]
        {
            CareZone.Chest, CareZone.Back, CareZone.HindLegs
        });

        private readonly ZoneCare[] careByZone = new ZoneCare[AllZones.Count];
        private readonly HashSet<CareZone> activeLice = new HashSet<CareZone>();
        private readonly ShopDog[] stock =
        {
            new ShopDog("麦芽", "安静亲人", "浅金色", true),
            new ShopDog("杏仁", "活泼好动", "深金色", false)
        };

        public PetShopState(bool liceOrder = false, PetShopRetailPrices retailPrices = null)
        {
            Stock = Array.AsReadOnly(stock);
            Retail = new PetShopRetail(this, retailPrices);
            Reset(liceOrder);
        }

        public IReadOnlyList<ShopDog> Stock { get; }
        public PetShopRetail Retail { get; }
        public CatCareOrder CatCare { get; } = new CatCareOrder();
        public int Balance => InitialBalance + (CareFinished ? ServiceFee : 0)
            + (SaleFinished ? SalePrice : 0) + Retail.Income + CatCare.Income;
        public int InventoryCount => (stock[0].Sold ? 0 : 1) + (stock[1].Sold ? 0 : 1);
        internal bool BusinessClosed { get; set; }
        internal string CurrentBuyerPreference => stock[0].Sold && !stock[1].Sold
            ? "希望找一只活泼好动的金毛，戴暖色方巾。" : BuyerPreference;
        public bool RequiresLice { get; private set; }
        public int LiceRemaining => activeLice.Count;
        public bool CareFinished { get; private set; }
        public bool SaleFinished { get; private set; }
        public bool IsFullyRinsed => Array.TrueForAll(careByZone, care => care.Rinsed >= 1f);
        public bool IsCareComplete => !FirstIncompleteZone.HasValue && LiceRemaining == 0;

        public CareZone? FirstIncompleteZone
        {
            get
            {
                foreach (CareZone zone in AllZones)
                {
                    if (!GetCare(zone).Complete)
                        return zone;
                }

                return null;
            }
        }

        public static string ZoneName(CareZone zone) => ZoneNames[(int)zone];

        public ZoneCare GetCare(CareZone zone) => careByZone[(int)zone];

        public void Reset(bool liceOrder)
        {
            ResetDayCare(liceOrder);
            Retail.Reset();
            foreach (ShopDog dog in stock)
            {
                dog.Style = PetStyle.None;
                dog.Sold = false;
            }
        }

        internal void ResetDayCare(bool liceOrder)
        {
            BusinessClosed = false;
            RequiresLice = liceOrder;
            CareFinished = false;
            SaleFinished = false;
            CatCare.Reset();
            Array.Clear(careByZone, 0, careByZone.Length);
            activeLice.Clear();

            if (RequiresLice)
                activeLice.UnionWith(LiceZones);

        }

        internal void RestoreDayResults(bool dogCare, bool dogSale, bool catCare)
        {
            CareFinished = dogCare;
            SaleFinished = dogSale;
            CatCare.LoadReceipt(catCare);
        }

        public CareTool? NextCareTool(CareZone zone)
        {
            ZoneCare care = GetCare(zone);
            if (care.Wetted < 1f)
                return CareTool.Wet;
            if (care.Scrubbed < 1f)
                return CareTool.Soap;
            if (care.Rinsed < 1f)
                return CareTool.Rinse;
            return care.Complete ? (CareTool?)null : CareTool.Dry;
        }

        public bool ApplyCare(CareZone zone, CareTool tool, float amount)
        {
            if (BusinessClosed || CareFinished || !(amount > 0f) || NextCareTool(zone) != tool)
                return false;

            int index = (int)zone;
            ZoneCare care = careByZone[index];
            switch (tool)
            {
                case CareTool.Wet:
                    care.Wetted = Math.Min(1f, care.Wetted + amount);
                    break;
                case CareTool.Soap:
                    care.Scrubbed = Math.Min(1f, care.Scrubbed + amount);
                    break;
                case CareTool.Rinse:
                    care.Rinsed = Math.Min(1f, care.Rinsed + amount);
                    break;
                case CareTool.Dry:
                    care.Dryness = Math.Min(1f, care.Dryness + amount);
                    break;
            }

            careByZone[index] = care;
            return true;
        }

        public bool HasLouse(CareZone zone) => activeLice.Contains(zone);

        public bool TryCatchLouse(CareZone zone) => !BusinessClosed && !CareFinished && activeLice.Remove(zone);

        public string GetCareHint(CareZone zone)
        {
            switch (NextCareTool(zone))
            {
                case CareTool.Wet: return $"{ZoneName(zone)}还要打湿。";
                case CareTool.Soap: return $"{ZoneName(zone)}还要涂泡沫和搓洗。";
                case CareTool.Rinse: return $"{ZoneName(zone)}还有泡沫需要冲净。";
                case CareTool.Dry: return $"{ZoneName(zone)}还要吹干。";
                default: return $"{ZoneName(zone)}已洗护完成。";
            }
        }

        public bool TryFinishCare(out string reason)
        {
            if (BusinessClosed)
            {
                reason = "今天已经打烊。";
                return false;
            }
            if (CareFinished)
            {
                reason = "寄洗单已结算。";
                return false;
            }

            CareZone? incomplete = FirstIncompleteZone;
            if (incomplete.HasValue)
            {
                reason = GetCareHint(incomplete.Value);
                return false;
            }

            if (LiceRemaining > 0)
            {
                reason = $"还有 {LiceRemaining} 只虱子，继续拨毛检查。";
                return false;
            }

            CareFinished = true;
            reason = $"顾客接回宠物，收到洗护费 {ServiceFee}。";
            return true;
        }

        public bool SetStyle(int dogIndex, PetStyle style)
        {
            if (BusinessClosed || !HasDog(dogIndex) || (style & AvailableStyles) != style)
                return false;

            stock[dogIndex].Style = style;
            return true;
        }

        public string GetSaleMismatch(int dogIndex)
        {
            if (BusinessClosed) return "今天已经打烊。";
            if (SaleFinished)
                return "售卖单已结算。";
            if (!HasDog(dogIndex))
                return "请先选择一只店内待售犬。";

            ShopDog dog = stock[dogIndex];
            if (!stock[0].Sold && !dog.IsCalm)
                return $"{dog.Name}比较活泼，顾客想找一只安静亲人的狗。";
            if ((dog.Style & PetStyle.Bandana) == 0)
                return $"{dog.Name}符合性格偏好，顾客还想给它戴上暖色方巾。";

            return null;
        }

        public bool TrySell(int dogIndex, out string reason)
        {
            reason = GetSaleMismatch(dogIndex);
            if (reason != null)
                return false;
            if (Retail.HandsOccupied)
            {
                reason = "请先将手中用品结账，或把商品、备货箱放回原位，再办理售犬。";
                return false;
            }

            ShopDog dog = stock[dogIndex];
            dog.Sold = true;
            SaleFinished = true;
            reason = $"{dog.Name}找到新主人，收到售卖收入 {SalePrice}。";
            return true;
        }

        private bool HasDog(int dogIndex)
        {
            return dogIndex >= 0 && dogIndex < stock.Length && !stock[dogIndex].Sold;
        }
    }
}
