using System;
using System.Linq;

namespace PetShop
{
    [Serializable]
    public sealed class PetShopRetailPrices
    {
        // The serialized field names are also the labels on the scene's Inspector.
        public int 外用驱虫用品 = 18;
        public int 袋装犬粮 = 24;
        public int 盘卷牵引绳 = 16;
        public int 木柄针梳 = 12;
        public int 犬用咬咬玩具 = 15;
        public int 浅釉陶瓷食盆 = 22;
        public int 松巷宠物洗护液 = 19;

        internal int[] ForOpening()
        {
            int[] prices = { 外用驱虫用品, 袋装犬粮, 盘卷牵引绳, 木柄针梳, 犬用咬咬玩具, 浅釉陶瓷食盆, 松巷宠物洗护液 };
            // A full day of goods, grooming, and dog sales must fit in the integer ledger.
            int maxPrice = (int.MaxValue - PetShopState.ServiceFee - PetShopState.SalePrice - CatCareOrder.Price)
                / PetShopRetail.MaxDailySales;
            for (int i = 0; i < prices.Length; i++)
                prices[i] = Math.Min(maxPrice, Math.Max(1, prices[i]));
            return prices;
        }
    }

    public sealed class PetShopRetail
    {
        private static readonly string[] Names =
        {
            "犬用外用驱虫用品", "松巷成犬粮", "盘卷牵引绳", "木柄针梳", "犬用咬咬玩具", "浅釉陶瓷食盆", "松巷宠物洗护液"
        };

        internal static int ProductCount => Names.Length;
        public const int Count = 56;
        public const int Feed = 1, Toy = 4, Shampoo = 6;
        private static readonly int[] ProductsBySlot =
        {
            // Original positions, followed by two extra decks per island face.
            0, 1, 2, 3, 4, 5,
            1, 4, 5, 3, 5, 0, 1, 0, 5, 6, 4, 6,
            // West wall: two bays, bottom to top, two items per deck.
            1, 1, 0, 6, 3, 2,
            1, 1, 0, 6, 3, 4,
            // Under the observation windows: three bays in the same order.
            4, 5, 4, 3, 0, 4,
            0, 5, 0, 3, 0, 6,
            5, 4, 0, 6, 4, 3,
            // The upper two decks of each west wall bay.
            6, 5, 4, 3,
            0, 6, 4, 5
        };
        private static readonly int[] OpeningReserve = { 0, 4, 0, 0, 2, 0, 3 };
        public static int OpeningShelfUnits { get; } = ProductsBySlot.Count(type => type != Feed);
        internal static int MaxDailySales { get; } = OpeningShelfUnits + OpeningReserve.Sum();

        private readonly PetShopState state;
        private readonly int[] prices;
        private readonly bool[] sold = new bool[Count];
        private readonly bool[] empty = new bool[Count];
        private readonly int[] reserve = new int[Names.Length];
        private readonly int[] soldByType = new int[Names.Length];

        internal PetShopRetail(PetShopState state, PetShopRetailPrices retailPrices)
        {
            this.state = state;
            prices = (retailPrices ?? new PetShopRetailPrices()).ForOpening();
        }

        public int Held { get; private set; } = -1;
        public int BoxType { get; private set; } = -1;
        public int BoxUnits { get; private set; }
        public bool HandsOccupied => Held >= 0 || BoxType >= 0;
        public int UnitsSold { get; private set; }
        public int Income { get; private set; }
        // Retail stock includes a unit being carried to checkout. Backroom stock
        // joins this count only once a unit has been placed in its retail slot.
        public int Remaining { get; private set; }

        private static bool Exists(int slot) => slot >= 0 && slot < Count;
        private static bool ValidType(int type) => type >= 0 && type < Names.Length;
        internal static int ProductType(int slot) => Exists(slot) ? ProductsBySlot[slot] : -1;
        public static string ProductName(int type) => ValidType(type) ? Names[type] : string.Empty;
        public int ReserveUnits(int type) => ValidType(type) ? reserve[type] : 0;
        public int UnitsSoldAt(int type) => ValidType(type) ? soldByType[type] : 0;
        public string Name(int slot) => Exists(slot) ? Names[ProductsBySlot[slot]] : string.Empty;
        public int Price(int slot) => Exists(slot) ? prices[ProductsBySlot[slot]] : 0;
        // Sold records a receipt at this slot. The same slot can later be refilled.
        public bool Sold(int slot) => Exists(slot) && sold[slot];
        public bool EmptySlot(int slot) => Exists(slot) && empty[slot];
        public bool OnShelf(int slot) => Exists(slot) && Held != slot && !empty[slot];

        public int OnShelfCount(int type)
        {
            int count = 0;
            for (int slot = 0; slot < Count; slot++)
                if (ProductsBySlot[slot] == type && OnShelf(slot)) count++;
            return count;
        }

        public bool TryTakeBox(int type)
        {
            if (state.BusinessClosed || HandsOccupied || ReserveUnits(type) == 0)
                return false;
            BoxType = type;
            BoxUnits = reserve[type];
            reserve[type] = 0;
            return true;
        }

        public bool TryReturnBox()
        {
            if (BoxType < 0) return false;
            reserve[BoxType] += BoxUnits;
            BoxType = -1;
            BoxUnits = 0;
            return true;
        }

        public bool TryRestock(int slot)
        {
            if (state.BusinessClosed || BoxUnits == 0 || !EmptySlot(slot) || ProductType(slot) != BoxType)
                return false;
            empty[slot] = false;
            Remaining++;
            if (--BoxUnits == 0) BoxType = -1;
            return true;
        }

        public bool TryTake(int slot)
        {
            if (state.BusinessClosed || HandsOccupied || !OnShelf(slot))
                return false;
            Held = slot;
            return true;
        }

        public bool TryReturn(int slot)
        {
            if (!Exists(slot) || Held != slot)
                return false;
            Held = -1;
            return true;
        }

        public bool TryCheckout(out string reason)
        {
            if (state.BusinessClosed || Held == -1)
            {
                reason = state.BusinessClosed ? "今天已打烊。" : "请先从货架拿一件用品。";
                return false;
            }

            int slot = Held;
            int price = Price(slot);
            if ((long)Income + price + PetShopState.ServiceFee + PetShopState.SalePrice + CatCareOrder.Price > int.MaxValue)
            {
                reason = "今日账本已满，请留到下个营业日结账。";
                return false;
            }
            Held = -1;
            sold[slot] = true;
            empty[slot] = true;
            soldByType[ProductType(slot)]++;
            UnitsSold++;
            Remaining--;
            Income += price;
            reason = $"{Name(slot)}已结账，收到 ¥{price}。";
            return true;
        }

        internal void WriteSnapshot(PetShopDayRecord record)
        {
            record.empty = (bool[])empty.Clone();
            record.soldSlots = (bool[])sold.Clone();
            record.reserve = (int[])reserve.Clone();
            record.unitSales = (int[])soldByType.Clone();
            record.goodsIncome = Income;
        }

        internal void ReadSnapshot(PetShopDayRecord record)
        {
            Held = BoxType = -1;
            BoxUnits = 0;
            record.empty.CopyTo(empty, 0);
            record.soldSlots.CopyTo(sold, 0);
            record.reserve.CopyTo(reserve, 0);
            record.unitSales.CopyTo(soldByType, 0);
            Income = record.goodsIncome;
            UnitsSold = soldByType.Sum();
            Remaining = empty.Count(slotEmpty => !slotEmpty);
        }

        internal void Reset()
        {
            Held = -1;
            BoxType = -1;
            BoxUnits = 0;
            Income = 0;
            UnitsSold = 0;
            Remaining = OpeningShelfUnits;
            OpeningReserve.CopyTo(reserve, 0);
            Array.Clear(soldByType, 0, soldByType.Length);
            Array.Clear(sold, 0, sold.Length);
            for (int slot = 0; slot < Count; slot++)
                empty[slot] = ProductType(slot) == Feed;
        }
    }
}
