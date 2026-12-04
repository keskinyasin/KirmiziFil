namespace KirmiziFil.Web.Entities;

public class WorkshopSession
{
    public int Id { get; set; }

    public int WorkshopId { get; set; }

    public Workshop? Workshop { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }
}
