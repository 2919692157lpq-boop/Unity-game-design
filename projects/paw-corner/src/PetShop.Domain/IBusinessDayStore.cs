namespace PetShop
{
    // Read returns a validated day boundary or null. A failed Write must leave
    // the previous boundary intact so that gameplay can retry the same action.
    internal interface IBusinessDayStore
    {
        PetShopDayRecord Read(out string message);
        bool Write(PetShopDayRecord data, out string message);
    }
}
