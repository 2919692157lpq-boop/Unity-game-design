using System;
using System.Collections.Generic;

namespace PetShop
{
    internal sealed partial class PetShopBusinessDay
    {
        internal static readonly IReadOnlyList<int> OrderTypes = Array.AsReadOnly(new[]
            { PetShopRetail.Feed, PetShopRetail.Shampoo, PetShopRetail.Toy });
        private readonly IBusinessDayStore save;
        private long openingCash;
        private int[] draft = new int[PetShopRetail.ProductCount];
        private int[] transit = new int[PetShopRetail.ProductCount];
        private int[] lastArrival = new int[PetShopRetail.ProductCount];
        private int unmetFeed;
        private PetShopDayRecord lastBoundary;
        internal int DreamClueDay { get; private set; }
        internal bool DoorBuffered { get; private set; }
        internal bool CanFitDreamPad => !state.BusinessClosed && DreamClueDay > 0 && DreamClueDay < DayNumber && !DoorBuffered;

        internal bool RememberDreamLatch(out string reason)
        {
            reason = string.Empty;
            if (!state.BusinessClosed) return false;
            if (DreamClueDay > 0) return true;
            var record = Snapshot();
            record.dreamClueDay = DayNumber;
            return Commit(record, out reason);
        }

        internal bool TryFitDreamPad(out string reason)
        {
            reason = string.Empty;
            if (!CanFitDreamPad || lastBoundary == null) return false;
            // Preserve exactly the latest business boundary. A midday door repair
            // must neither serialize a half-finished order nor reset the live shop.
            var record = lastBoundary.WithDoorBuffer();
            if (save != null && !save.Write(record, out reason))
            {
                SaveNotice = reason;
                return false;
            }
            lastBoundary = record;
            DoorBuffered = true;
            SaveNotice = null;
            return true;
        }

        public int DayNumber { get; private set; } = 1;
        public int TodayIncome => state.Balance;
        public long PurchaseExpense { get; private set; }
        public long CashBalance => openingCash + TodayIncome - PurchaseExpense;
        public bool PurchaseConfirmed { get; private set; }
        public string SaveNotice { get; private set; }
        public long DraftCost => PriceOrder(draft);
        public int DraftQuantity(int type) => UnitCost(type) > 0 ? draft[type] : 0;
        public int InTransit(int type) => UnitCost(type) > 0 ? transit[type] : 0;
        public int LastArrival(int type) => UnitCost(type) > 0 ? lastArrival[type] : 0;
        public int UnmetUnits(int type) => type == PetShopRetail.Feed ? unmetFeed : 0;

        public static int UnitCost(int type) => type switch
        {
            PetShopRetail.Feed => 12, PetShopRetail.Shampoo => 9, PetShopRetail.Toy => 7, _ => 0
        };

        public static int TargetUnits(int type) => type switch
        {
            PetShopRetail.Feed => 8, PetShopRetail.Shampoo => 6, PetShopRetail.Toy => 3, _ => 0
        };

        public int SuggestedUnits(int type)
        {
            if (UnitCost(type) == 0) return 0;
            long stock = (long)Retail.OnShelfCount(type) + Retail.ReserveUnits(type) + transit[type];
            return (int)Math.Max(0L, TargetUnits(type) - stock);
        }

        private static long PriceOrder(int[] units)
        {
            long cost = 0;
            foreach (int type in OrderTypes) cost += (long)units[type] * UnitCost(type);
            return cost;
        }

        public bool TryClose(out string reason)
        {
            if (state.BusinessClosed) { reason = "今天已经打烊。"; return false; }
            var pending = new List<string>();
            if (careAccepted && !state.CareFinished) pending.Add("交还栗子并收护理费");
            if (state.CatCare.Active) pending.Add("交还芝麻并收护理费");
            if (FeedRequest == PetShopFeedRequest.Accepted) pending.Add("交付散客犬粮单");
            if (buyerAccepted && !state.SaleFinished) pending.Add("完成已接买家的售犬单");
            if (Retail.Held >= 0) pending.Add("结清或放回手中商品");
            if (Retail.BoxType >= 0) pending.Add("把备货箱放回储物间");
            if (pending.Count > 0)
            {
                reason = "打烊前请先" + string.Join("、", pending) + "。";
                return false;
            }
            var next = Snapshot();
            next.closed = true;
            next.unmetFeed = FeedRequest != PetShopFeedRequest.Completed && !HasFeedToSupply ? 1 : 0;
            if (!Commit(next, out reason)) return false;
            reason = "今日已打烊，可以查看日结并安排进货。";
            return true;
        }

        public bool SetDraftQuantity(int type, int units)
        {
            if (!state.BusinessClosed || PurchaseConfirmed || UnitCost(type) == 0 || units < 0 ||
                units > int.MaxValue - Retail.ReserveUnits(type)) return false;
            if (draft[type] == units) return true;
            var next = Snapshot();
            next.draft[type] = units;
            return Commit(next, out _);
        }

        public bool TryConfirmPurchase(out string reason)
        {
            if (!state.BusinessClosed) { reason = "请在打烊后确认进货。"; return false; }
            if (PurchaseConfirmed) { reason = "这笔进货已经确认。"; return false; }
            if (DraftCost > CashBalance) { reason = "余额不足，请减少订货数量。"; return false; }
            var next = Snapshot();
            next.purchaseConfirmed = true;
            next.expense = DraftCost;
            next.transit = (int[])draft.Clone();
            if (!Commit(next, out reason)) return false;
            reason = PurchaseExpense == 0 ? "已确认本次不订货。" : $"订货已确认，支出 ¥{PurchaseExpense}。";
            return true;
        }

        public bool StartNextDay(out string reason)
        {
            if (!state.BusinessClosed) { reason = "今天仍在营业。"; return false; }
            if (!PurchaseConfirmed && DraftCost > 0) { reason = "请先确认订货，或把数量调为零再开店。"; return false; }
            var next = Snapshot();
            next.day++;
            next.openingCash = CashBalance;
            next.closed = false;
            next.paused = true;
            next.dogCarePaid = next.dogSoldToday = next.catCarePaid = false;
            next.feedOrder = (int)PetShopFeedRequest.Available;
            next.receivedFeedCases = next.unmetFeed = next.goodsIncome = 0;
            next.expense = 0;
            next.purchaseConfirmed = false;
            foreach (int type in OrderTypes)
            {
                next.reserve[type] += next.transit[type];
                next.lastArrival[type] = next.transit[type];
            }
            Array.Clear(next.transit, 0, next.transit.Length);
            Array.Clear(next.draft, 0, next.draft.Length);
            Array.Clear(next.soldSlots, 0, next.soldSlots.Length);
            Array.Clear(next.unitSales, 0, next.unitSales.Length);
            if (!Commit(next, out reason)) return false;
            reason = $"第 {DayNumber} 天已开始，可在柜台恢复接客。";
            return true;
        }

        private PetShopDayRecord Snapshot()
        {
            var data = new PetShopDayRecord
            {
                version = PetShopDayRecord.CurrentVersion, day = DayNumber, closed = state.BusinessClosed, paused = IntakePaused,
                dreamClueDay = DreamClueDay, doorBuffered = DoorBuffered,
                openingCash = openingCash, expense = PurchaseExpense, purchaseConfirmed = PurchaseConfirmed,
                feedOrder = (int)FeedRequest, receivedFeedCases = ReceivedFeedCases, unmetFeed = unmetFeed,
                dogCarePaid = state.CareFinished, dogSoldToday = state.SaleFinished, catCarePaid = state.CatCare.Paid,
                hasLice = state.RequiresLice, dogsSold = new bool[state.Stock.Count], dogStyles = new int[state.Stock.Count],
                transit = (int[])transit.Clone(), draft = (int[])draft.Clone(), lastArrival = (int[])lastArrival.Clone()
            };
            for (int i = 0; i < state.Stock.Count; i++)
            {
                data.dogsSold[i] = state.Stock[i].Sold;
                data.dogStyles[i] = (int)state.Stock[i].Style;
            }
            Retail.WriteSnapshot(data);
            return data;
        }

        private void Restore(PetShopDayRecord data)
        {
            lastBoundary = data;
            DreamClueDay = data.dreamClueDay;
            DoorBuffered = data.doorBuffered;
            state.ResetDayCare(data.hasLice);
            state.RestoreDayResults(data.dogCarePaid, data.dogSoldToday, data.catCarePaid);
            for (int i = 0; i < state.Stock.Count; i++)
            {
                state.Stock[i].Sold = data.dogsSold[i];
                state.Stock[i].Style = (PetStyle)data.dogStyles[i];
            }
            state.BusinessClosed = data.closed;
            IntakePaused = data.paused;
            careAccepted = buyerAccepted = false;
            DayNumber = data.day;
            openingCash = data.openingCash;
            PurchaseExpense = data.expense;
            PurchaseConfirmed = data.purchaseConfirmed;
            FeedRequest = (PetShopFeedRequest)data.feedOrder;
            ReceivedFeedCases = data.receivedFeedCases;
            unmetFeed = data.unmetFeed;
            Retail.ReadSnapshot(data);
            draft = data.draft;
            transit = data.transit;
            lastArrival = data.lastArrival;
        }

        // Save the complete *next* state before publishing it to gameplay. A failed
        // write leaves stock, receipts and cash intact for the same button to retry.
        private bool Commit(PetShopDayRecord next, out string reason)
        {
            if (save != null && !save.Write(next, out reason))
            {
                SaveNotice = reason;
                return false;
            }
            Restore(next);
            SaveNotice = null;
            reason = string.Empty;
            return true;
        }

        private void ResetBooks()
        {
            DayNumber = 1;
            DreamClueDay = 0;
            DoorBuffered = false;
            lastBoundary = null;
            openingCash = PurchaseExpense = 0;
            PurchaseConfirmed = false;
            unmetFeed = 0;
            Array.Clear(draft, 0, draft.Length);
            Array.Clear(transit, 0, transit.Length);
            Array.Clear(lastArrival, 0, lastArrival.Length);
            if (save != null && !save.Write(Snapshot(), out string reason)) SaveNotice = reason;
            else SaveNotice = null;
        }
    }
}
