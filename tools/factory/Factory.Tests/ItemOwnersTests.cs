using Factory.Cli;

namespace Factory.Tests;

// One test per scenario of the spec item-ownership, and the cases around them.
public class ItemOwnersTests
{
    static readonly ItemOwners Owners = new(["api", "pilot", "shop"]);

    static void Belongs(ItemOwner owner, params string[] repos)
    {
        Assert.Equal(repos, owner.Repos);
        Assert.Equal((false, repos.Length == 0), (owner.Unassigned, owner.Global));
    }

    [Fact]
    public void A_task_belongs_to_each_repo_it_is_labelled_with()
    {
        Belongs(Owners.OfTask(["build", "shop", "API"]), "api", "shop");
        Belongs(Owners.OfTask(["global", "api"]), "api"); // index warns about the two together
    }

    [Fact]
    public void A_task_labelled_global_belongs_to_no_repo() => Belongs(Owners.OfTask(["ready-for-agent", "Global"]));

    [Fact]
    public void A_task_with_neither_label_is_unassigned_not_global()
    {
        var owner = Owners.OfTask(["ready-for-agent"]);
        Assert.Empty(owner.Repos);
        Assert.Equal((true, false), (owner.Unassigned, owner.Global));
    }

    [Fact]
    public void A_task_on_a_repos_own_board_belongs_to_that_repo() => Belongs(Owners.OfTask([], board: "pilot"), "pilot");

    [Fact]
    public void A_doc_with_no_repos_is_global() => Belongs(Owners.OfDoc("research/paging", []));

    [Fact]
    public void A_doc_belongs_to_the_repos_it_names()
    {
        Belongs(Owners.OfDoc("research/paging", ["api", "Shop"]), "api", "shop");
        Belongs(Owners.OfDoc("research/paging", ["apo"]), "apo");
    }

    [Fact]
    public void A_repo_doc_belongs_to_its_own_repo() => Belongs(Owners.OfDoc("repos/api", []), "api");

    [Theory]
    [InlineData("api: Paging uses cursors")]
    [InlineData("API: Paging uses cursors")]
    public void A_decision_belongs_to_the_repo_that_starts_its_title(string title) => Belongs(Owners.OfDecision(title), "api");

    [Theory]
    [InlineData("note: Paging uses cursors")]
    [InlineData("api paging uses cursors")]
    [InlineData("The api: paging")]
    public void A_decision_with_any_other_title_is_global(string title) => Belongs(Owners.OfDecision(title));

    [Fact]
    public void A_decision_on_a_repos_own_board_belongs_to_that_repo() => Belongs(Owners.OfDecision("note: x", board: "pilot"), "pilot");

    [Fact]
    public void A_change_or_spec_belongs_to_the_repo_whose_store_holds_it()
    {
        Belongs(ItemOwners.OfStore("api"), "api");
        Belongs(ItemOwners.OfStore(null));
    }
}
