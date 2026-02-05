namespace Bakin.Bank_System
{
    public class Restriction
    {
        public string VarName { get; set; }
        public RestrictionType Type { get; set; }
        public string TypeAsString => Type.ToString().ToLower();
    }
    
    public enum RestrictionType
    {
        Quantity,
        Weight
    }
}