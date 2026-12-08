namespace ASPCoreFirstApp.Models.VM;

public class MovieReviewsViewModel
{
    public Movie Movie { get; set; } = new Movie();
    public List<Review> Reviews { get; set; } = new();
}