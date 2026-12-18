namespace PetShop
{
    internal enum PetShopFeedRequest { Available, Accepted, Completed }

    internal enum PetShopDayPhase
    {
        AwaitingCare,
        Caring,
        AwaitingBuyer,
        Selling,
        Trading,
        Closed
    }

    internal sealed partial class PetShopBusinessDay
    {
        private readonly PetShopState state;
        private bool careAccepted;
        private bool buyerAccepted;

        public PetShopBusinessDay(PetShopState state, IBusinessDayStore save = null)
        {
            this.state = state;
            this.save = save;
            if (save != null)
            {
                var snapshot = save.Read(out string message);
                SaveNotice = message;
                if (snapshot != null) Restore(snapshot);
            }
        }

        public PetShopDayPhase Phase
        {
            get
            {
                if (state.BusinessClosed)
                    return PetShopDayPhase.Closed;
                if (state.SaleFinished || (state.CareFinished && state.InventoryCount == 0))
                    return PetShopDayPhase.Trading;
                if (state.CareFinished)
                    return buyerAccepted ? PetShopDayPhase.Selling : PetShopDayPhase.AwaitingBuyer;
                return careAccepted ? PetShopDayPhase.Caring : PetShopDayPhase.AwaitingCare;
            }
        }

        public int CareIncome => state.CareFinished ? PetShopState.ServiceFee : 0;
        public int SaleIncome => state.SaleFinished ? PetShopState.SalePrice : 0;
        public string CurrentBuyerPreference => state.CurrentBuyerPreference;
        public PetShopRetail Retail => state.Retail;
        public bool IntakePaused { get; private set; }
        public PetShopFeedRequest FeedRequest { get; private set; }
        public int ReceivedFeedCases { get; private set; }
        public bool HasFeedToSupply => Retail.ReserveUnits(PetShopRetail.Feed) > 0 ||
            Retail.BoxType == PetShopRetail.Feed || PetShopRetail.ProductType(Retail.Held) == PetShopRetail.Feed ||
            Retail.OnShelfCount(PetShopRetail.Feed) > 0;

        public bool AcceptFeedRequest()
        {
            if (!CanAcceptNew || FeedRequest != PetShopFeedRequest.Available || !HasFeedToSupply) return false;
            FeedRequest = PetShopFeedRequest.Accepted;
            return true;
        }

        public bool CheckoutGoods(out string receipt)
        {
            int type = PetShopRetail.ProductType(Retail.Held);
            if (!Retail.TryCheckout(out receipt)) return false;
            if (FeedRequest == PetShopFeedRequest.Accepted && type == PetShopRetail.Feed)
                FeedRequest = PetShopFeedRequest.Completed;
            return true;
        }

        internal bool CanReceiveFeedCase => ReceivedFeedCases==0 && Phase!=PetShopDayPhase.Closed;
        internal bool TryReceiveFeedCase()
        {
            if (!CanReceiveFeedCase) return false;
            ReceivedFeedCases++;
            return true;
        }
        public bool CanAcceptNew => !state.BusinessClosed && !IntakePaused;
        public string ServiceStatus => state.BusinessClosed ? "已打烊" : IntakePaused ? "暂停接客" : "营业中";

        public bool TryToggleIntake()
        {
            if (state.BusinessClosed) return false;
            IntakePaused = !IntakePaused;
            return true;
        }

        public bool AcceptCareOrder()
        {
            if (!CanAcceptNew || Phase != PetShopDayPhase.AwaitingCare || state.CatCare.Active)
                return false;

            careAccepted = true;
            return true;
        }

        public bool AcceptCatCareOrder() => CanAcceptNew && Phase != PetShopDayPhase.Caring
            && state.CatCare.TryAccept();

        public bool TryFinishCare(out string reason)
        {
            if (Phase == PetShopDayPhase.Caring)
                return state.TryFinishCare(out reason);

            reason = state.CareFinished ? "寄洗单已结算。" : "请先接下栗子的洗护单。";
            return false;
        }

        public bool AcceptBuyer()
        {
            if (!CanAcceptNew || Phase != PetShopDayPhase.AwaitingBuyer || state.CatCare.Active || state.InventoryCount == 0)
                return false;

            buyerAccepted = true;
            return true;
        }

        public string GetSaleMismatch(int selectedDog) =>
            GetReceptionMessage() ?? state.GetSaleMismatch(selectedDog);

        public bool TrySell(int selectedDog, out string reason)
        {
            reason = GetReceptionMessage();
            return reason == null && state.TrySell(selectedDog, out reason);
        }

        public void Reset(bool withLice)
        {
            state.Reset(withLice);
            careAccepted = false;
            buyerAccepted = false;
            IntakePaused = false;
            FeedRequest = PetShopFeedRequest.Available;
            ReceivedFeedCases = 0;
            ResetBooks();
        }

        private string GetReceptionMessage() => state.CatCare.Active ? "请先完成芝麻的护理并交还主人。" : Phase switch
        {
            PetShopDayPhase.AwaitingCare or PetShopDayPhase.Caring => "请先完成栗子的洗护并结算。",
            PetShopDayPhase.AwaitingBuyer => "请先接待买家。",
            PetShopDayPhase.Trading => "当前没有待结算的买家。",
            PetShopDayPhase.Closed => "今天已经打烊。",
            _ => null
        };
    }
}
