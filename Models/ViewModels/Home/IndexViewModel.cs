namespace linc.Models.ViewModels.Home
{
    public class IndexViewModel
    {
        /// <summary>
        /// The latest published issue (by release date), shown in the hero; null when there is none.
        /// </summary>
        public IssueViewModel CurrentIssue { get; set; }

        public CountsViewModel CountsViewModel { get; set; }

        public PortfolioViewModel PortfolioViewModel { get; set; }

        public ReviewsViewModel ReviewsViewModel { get; set; }

        public AuthorsViewModel AuthorsViewModel { get; set; }
    }
}
