using System;

namespace PetShop
{
    // Day boundaries contain no active interaction, carried item, or unpaid guest.
    [Serializable]
    internal sealed class PetShopDayRecord
    {
        internal const int CurrentVersion = 1;
        public int version, day, feedOrder, unmetFeed, receivedFeedCases, goodsIncome;
        // Older v1 records have neither optional field; zero means no discovery yet.
        public int dreamClueDay;
        public bool doorBuffered;
        public long openingCash, expense;
        public bool closed, paused, hasLice, dogCarePaid, dogSoldToday, catCarePaid, purchaseConfirmed;
        public bool[] dogsSold, empty, soldSlots;
        public int[] dogStyles, reserve, unitSales, draft, transit, lastArrival;

        public PetShopDayRecord WithDoorBuffer()
        {
            var copy = (PetShopDayRecord)MemberwiseClone();
            copy.doorBuffered = true;
            return copy;
        }

        public bool IsValid()
        {
            int types = PetShopRetail.ProductCount;
            if (version != CurrentVersion || day <= 0 || day == int.MaxValue || dreamClueDay < 0 || dreamClueDay > day ||
                (doorBuffered && (dreamClueDay == 0 || dreamClueDay >= day)) || openingCash < 0 ||
                openingCash > long.MaxValue - int.MaxValue || goodsIncome < 0 ||
                goodsIncome > int.MaxValue - PetShopState.ServiceFee - PetShopState.SalePrice - CatCareOrder.Price ||
                expense < 0 || feedOrder < 0 || feedOrder > 2 || unmetFeed < 0 || unmetFeed > 1 ||
                receivedFeedCases < 0 || receivedFeedCases > 1 ||
                dogsSold?.Length != 2 || dogStyles?.Length != 2 ||
                empty?.Length != PetShopRetail.Count || soldSlots?.Length != PetShopRetail.Count ||
                reserve?.Length != types || unitSales?.Length != types || draft?.Length != types ||
                transit?.Length != types || lastArrival?.Length != types) return false;
            if (dogStyles[0] < 0 || dogStyles[0] > 7 || dogStyles[1] < 0 || dogStyles[1] > 7 ||
                (dogSoldToday && !dogsSold[0] && !dogsSold[1]) ||
                feedOrder == (int)PetShopFeedRequest.Accepted) return false;
            long transitCost = 0, sales = 0;
            for (int i = 0; i < types; i++)
            {
                if (reserve[i] < 0 || unitSales[i] < 0 || draft[i] < 0 || transit[i] < 0 || lastArrival[i] < 0 ||
                    ((long)transit[i] + reserve[i] > int.MaxValue) ||
                    (PetShopBusinessDay.UnitCost(i) == 0 && (reserve[i] | draft[i] | transit[i] | lastArrival[i]) != 0) ||
                    (purchaseConfirmed && draft[i] != transit[i]) || (!purchaseConfirmed && transit[i] != 0) ||
                    (!closed && draft[i] != 0)) return false;
                transitCost += (long)transit[i] * PetShopBusinessDay.UnitCost(i);
                sales += unitSales[i];
            }
            long revenue = goodsIncome + (dogCarePaid ? (long)PetShopState.ServiceFee : 0) +
                (dogSoldToday ? PetShopState.SalePrice : 0) + (catCarePaid ? CatCareOrder.Price : 0);
            if (sales > goodsIncome || (!closed && (purchaseConfirmed || expense != 0 || revenue != 0))) return false;
            return expense == transitCost && expense <= openingCash + revenue;
        }
    }
}
