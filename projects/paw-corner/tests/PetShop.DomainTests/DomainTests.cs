using System;
using PetShop;

internal static class DomainTests
{
    private const int Feed = PetShopRetail.Feed;
    private const int FeedSlot = 1;
    private static int assertions;

    private static void Main()
    {
        RetailAndPurchases();
        CareAndSale();
        CatCareAndRecovery();
        Console.WriteLine($"PASS PetShop.Domain: {assertions} assertions");
    }

    private static void Check(bool passed, string rule)
    {
        if (!passed) throw new InvalidOperationException("FAIL: " + rule);
        assertions++;
    }

    private static void RetailAndPurchases()
    {
        var store = new MemoryStore();
        var day = new PetShopBusinessDay(new PetShopState(), store);
        PetShopRetail retail = day.Retail;
        Check(retail.EmptySlot(FeedSlot) && retail.ReserveUnits(Feed) == 4, "opening stock");
        Check(day.AcceptFeedRequest() && !day.TryClose(out _), "accepted order prevents closing");
        Check(retail.TryTakeBox(Feed) && !retail.TryTake(0) && !retail.TryRestock(0), "wrong product");
        Check(retail.TryRestock(FeedSlot) && !retail.TryRestock(FeedSlot) && retail.BoxUnits == 3, "single restock");
        Check(retail.TryReturnBox() && !retail.TryReturnBox() && retail.ReserveUnits(Feed) == 3, "return case");
        Check(day.TryToggleIntake() && retail.TryTake(FeedSlot), "pickup during pause");
        Check(day.CheckoutGoods(out _) && !day.CheckoutGoods(out _) && day.CashBalance == 24 &&
            day.FeedRequest == PetShopFeedRequest.Completed, "one payment per order");
        Check(retail.TryTake(0) && !day.TryClose(out _) && retail.TryReturn(0), "hands must be empty");
        Check(day.TryClose(out _) && !retail.TryTake(0) && day.SuggestedUnits(Feed) == 5, "close and recommend");
        Check(day.SetDraftQuantity(Feed, 3) && !day.TryConfirmPurchase(out _) && !day.StartNextDay(out _),
            "unaffordable pending purchase");
        Check(day.SetDraftQuantity(Feed, 1) && day.DraftCost == 12, "change draft");
        store.RefuseWrite = true;
        Check(!day.TryConfirmPurchase(out _) && day.SaveNotice == MemoryStore.Refusal &&
            day.CashBalance == 24 && day.InTransit(Feed) == 0 && !store.Record.purchaseConfirmed,
            "a failed save leaves both the last boundary and live books unchanged");
        store.RefuseWrite = false;
        Check(day.TryConfirmPurchase(out _) && !day.TryConfirmPurchase(out _) && day.SaveNotice == null &&
            day.CashBalance == 12 && day.InTransit(Feed) == 1, "retry charges once");
        Check(day.RememberDreamLatch(out _) && !day.CanFitDreamPad, "latch discovery");
        var next = new PetShopBusinessDay(new PetShopState(), store);
        Check(next.Phase == PetShopDayPhase.Closed && next.PurchaseConfirmed && next.TodayIncome == 24,
            "restore closed boundary");
        Check(next.StartNextDay(out _) && !next.StartNextDay(out _) && next.IntakePaused &&
            next.LastArrival(Feed) == 1 && next.Retail.ReserveUnits(Feed) == 4 &&
            next.TodayIncome == 0 && next.CashBalance == 12, "single delivery on next day");
        Check(next.Retail.TryTake(0) && next.CanFitDreamPad && next.TryFitDreamPad(out _) &&
            next.Retail.Held == 0, "repair does not reset active interactions");
        var reloaded = new PetShopBusinessDay(new PetShopState(), store);
        Check(reloaded.DoorBuffered && !reloaded.CanFitDreamPad && reloaded.Retail.Held == -1 &&
            reloaded.Retail.OnShelf(0), "midday repair saves only the last boundary");
        Check(store.Record.version == 1 && store.Record.IsValid(), "v1 snapshot");
        store.Record.reserve = Array.Empty<int>();
        Check(!store.Record.IsValid(), "reject malformed inventory");
        Console.WriteLine("PASS restock, checkout, failed save retry, purchase, next-day arrival, dream latch");
    }

    private static void CareAndSale()
    {
        var state = new PetShopState(liceOrder: true);
        var day = new PetShopBusinessDay(state);
        Check(day.AcceptCareOrder() && !day.AcceptCatCareOrder() && !day.TryClose(out _), "exclusive care");
        Check(!state.ApplyCare(CareZone.Back, CareTool.Dry, 1f), "reject out-of-order care");
        foreach (CareZone zone in PetShopState.AllZones)
            foreach (CareTool step in new[] { CareTool.Wet, CareTool.Soap, CareTool.Rinse, CareTool.Dry })
                Check(state.ApplyCare(zone, step, 1f), $"dog care {zone}/{step}");
        Check(!day.TryFinishCare(out _) && state.LiceRemaining == 3, "dog care incomplete");
        foreach (CareZone zone in PetShopState.LiceZones)
            Check(state.TryCatchLouse(zone) && !state.TryCatchLouse(zone), "each louse once");
        Check(day.TryFinishCare(out _) && !day.TryFinishCare(out _) && day.TodayIncome == 35, "dog payment");
        Check(day.AcceptBuyer() && !day.TrySell(1, out _) && !day.TrySell(0, out _), "buyer checks");
        Check(state.SetStyle(0, PetStyle.Bandana) && day.TrySell(0, out _) && !day.TrySell(0, out _) &&
            day.Phase == PetShopDayPhase.Trading && day.TodayIncome == 155, "sale leaves shop open");
        Check(day.TryClose(out _) && day.StartNextDay(out _) && state.InventoryCount == 1 &&
            state.Stock[0].Sold && state.GetSaleMismatch(1) != null &&
            state.SetStyle(1, PetStyle.Bandana) && state.GetSaleMismatch(1) == null,
            "unsold dog matches next buyer");
        Console.WriteLine("PASS dog care, sale, manual close, retained animal");
    }

    private static void CatCareAndRecovery()
    {
        var settings = new Profile();
        var state = new PetShopState();
        var day = new PetShopBusinessDay(state);
        CatCareOrder cat = state.CatCare;
        cat.Mood.UseProfile(settings);
        Check(day.AcceptCatCareOrder() && day.TryToggleIntake() && !day.AcceptCareOrder(), "pause");
        Check(!cat.Tick(CatCareZone.Left, 0f, .1f) && !cat.TryDeliver(out _), "no progress without brushing");
        Check(cat.Mood.Touch(.2f) && !cat.Warning, "below warning");
        settings.WarningThreshold = .2f;
        Check(cat.Warning, "live threshold");
        Check(!cat.Mood.Touch(.7f) && cat.Hissing && cat.HissRemaining == settings.HissDuration &&
            !cat.Mood.Touch(.7f) && cat.HissCount == 1, "single hiss");
        cat.Tick(null, 0, .15f);
        Check(!cat.Hissing && cat.NeedsBreak, "cooldown");
        for (int i = 0; i < 20; i++) cat.Tick(null, 0, .15f);
        Check(!cat.NeedsBreak && !cat.Warning && cat.Tension == 0f, "calm after resting");
        foreach (CatCareStep step in new[] { CatCareStep.Brush, CatCareStep.Wet, CatCareStep.Lather,
            CatCareStep.Rinse, CatCareStep.Dry })
            foreach (CatCareZone zone in new[] { CatCareZone.Back, CatCareZone.Left, CatCareZone.Right })
            {
                for (int stroke = 0; stroke < 24 && cat.Progress(zone, step) < 1f; stroke++)
                {
                    cat.Tick(zone, 55f, .1f);
                    cat.Tick(null, 0, .15f);
                    cat.Tick(null, 0, .15f);
                }
                Check(cat.Progress(zone, step) == 1f, $"cat care {step}/{zone}");
            }
        Check(cat.TryDeliver(out _) && !cat.TryDeliver(out _) && day.TodayIncome == 45 &&
            day.IntakePaused && day.TryClose(out _), "cat delivery once while paused");
        Console.WriteLine("PASS cat care, live settings, pause, hiss recovery");
    }

    private sealed class Profile : ICatHandlingProfile
    {
        public float WarningThreshold { get; set; } = .5f;
        public float BurstThreshold => .9f;
        public float CalmThreshold => .1f;
        public float StressDecay => 1f;
        public float HissDuration => .15f;
        public float HissCooldown => 2f;
    }

    private sealed class MemoryStore : IBusinessDayStore
    {
        public const string Refusal = "test write refused";
        public bool RefuseWrite;
        public PetShopDayRecord Record;
        public PetShopDayRecord Read(out string message)
        {
            message = null;
            return Record;
        }

        public bool Write(PetShopDayRecord data, out string message)
        {
            message = RefuseWrite ? Refusal : null;
            if (RefuseWrite) return false;
            Check(data.IsValid(), "valid day snapshot");
            Record = data;
            return true;
        }
    }
}
