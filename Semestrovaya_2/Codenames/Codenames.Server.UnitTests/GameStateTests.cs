using Codenames.Shared;

namespace Codenames.Server.UnitTests;

[TestClass]
public sealed class GameStateTests
{
    private static (CodenamesGameState s, Player redSpy, Player redOp, Player blueSpy, Player blueOp) Setup()
    {
        var s = new CodenamesGameState();
        var a = s.AddPlayer("Alex", "Мужской")!;
        var b = s.AddPlayer("Maria", "Женский")!;
        var c = s.AddPlayer("Ivan", "Мужской")!;
        var d = s.AddPlayer("Olga", "Женский")!;
        s.StartGame();
        return (s, a, b, c, d);
    }

    [TestMethod]
    public void Roles_AssignedInJoinOrder()
    {
        var (s, a, b, c, d) = Setup();
        Assert.AreEqual("Red", a.Team); Assert.AreEqual("Spymaster", a.Role);
        Assert.AreEqual("Red", b.Team); Assert.AreEqual("Operative", b.Role);
        Assert.AreEqual("Blue", c.Team); Assert.AreEqual("Spymaster", c.Role);
        Assert.AreEqual("Blue", d.Team); Assert.AreEqual("Operative", d.Role);
    }

    [TestMethod]
    public void UserInfo_StoredAndBroadcast()
    {
        var (s, a, b, _, _) = Setup();
        var players = s.GetPlayers();
        Assert.AreEqual("Alex", players[0].Name);
        Assert.AreEqual("Мужской", players[0].Gender);
        Assert.AreEqual("Женский", players[1].Gender);
        Assert.AreEqual(a.Name, players[0].Name);
        Assert.AreEqual(b.Name, players[1].Name);
    }

    [TestMethod]
    public void FifthPlayer_Rejected()
    {
        var s = new CodenamesGameState();
        s.AddPlayer("a", "Мужской"); s.AddPlayer("b", "Женский");
        s.AddPlayer("c", "Мужской"); s.AddPlayer("d", "Женский");
        Assert.IsNull(s.AddPlayer("e", "Мужской"));
    }

    [TestMethod]
    public void Board_HasCorrectDistribution()
    {
        var (s, _, _, _, _) = Setup();
        var cards = s.GetCards(true);
        Assert.AreEqual(25, cards.Count);
        Assert.AreEqual(9, cards.Count(c => c.Secret == "Red"));
        Assert.AreEqual(8, cards.Count(c => c.Secret == "Blue"));
        Assert.AreEqual(7, cards.Count(c => c.Secret == "Neutral"));
        Assert.AreEqual(1, cards.Count(c => c.Secret == "Assassin"));
    }

    [TestMethod]
    public void Operative_CannotGiveClue()
    {
        var (s, _, redOp, _, _) = Setup();
        Assert.IsFalse(s.SetClue(redOp.Id, "слово", 2));
    }

    [TestMethod]
    public void Spymaster_CannotGuess()
    {
        var (s, redSpy, _, _, _) = Setup();
        Assert.IsTrue(s.SetClue(redSpy.Id, "слово", 2));
        Assert.IsFalse(s.Guess(redSpy.Id, 0).Accepted);
    }

    [TestMethod]
    public void Assassin_EndsGame_OtherTeamWins()
    {
        var (s, redSpy, redOp, _, _) = Setup();
        s.SetClue(redSpy.Id, "слово", 2);
        int assassin = s.GetCards(true).First(c => c.Secret == "Assassin").Index;
        var r = s.Guess(redOp.Id, assassin);
        Assert.IsTrue(r.GameOver);
        Assert.AreEqual("Blue", r.WinnerTeam);
    }

    [TestMethod]
    public void FindingAllTeamWords_Wins()
    {
        var (s, redSpy, redOp, _, _) = Setup();
        s.SetClue(redSpy.Id, "слово", 9);
        var reds = s.GetCards(true).Where(c => c.Secret == "Red").Select(c => c.Index).ToList();
        GuessResult last = new();
        foreach (int i in reds) last = s.Guess(redOp.Id, i);
        Assert.IsTrue(last.GameOver);
        Assert.AreEqual("Red", last.WinnerTeam);
    }

    [TestMethod]
    public void LastPlayerLeaves_ResetsSession()
    {
        var (s, a, b, c, d) = Setup();
        s.RemovePlayer(a.Id, out _); s.RemovePlayer(b.Id, out _);
        s.RemovePlayer(c.Id, out _); s.RemovePlayer(d.Id, out _);
        Assert.AreEqual("Waiting", s.Phase);
        Assert.AreEqual(0, s.GetCards(true).Count);
    }

    [TestMethod]
    public void MidGameLeave_ResetsRoundAndReassignsRoles()
    {
        var (s, a, b, c, d) = Setup();
        s.SetClue(a.Id, "слово", 2);

        s.RemovePlayer(c.Id, out bool reset);

        Assert.IsTrue(reset);
        Assert.AreEqual("Waiting", s.Phase);

        var players = s.GetPlayers();
        Assert.AreEqual(3, players.Count);
        Assert.AreEqual("Red", players[0].Team);
        Assert.AreEqual("Spymaster", players[0].Role);
        Assert.AreEqual("Red", players[1].Team);
        Assert.AreEqual("Operative", players[1].Role);
        Assert.AreEqual("Blue", players[2].Team);
        Assert.AreEqual("Spymaster", players[2].Role);
    }
}