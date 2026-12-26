using DotAndGame.Server;
using DotAndGame.Shared;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotAndGame.Server.UnitTests;

[TestClass]
public sealed class GameStateTests
{
    [TestMethod]
    public void FirstPlayer_GetsFirstPaletteColor()
    {
        var state = new GameState();

        Player? player = state.AddPlayer("Alex");

        Assert.IsNotNull(player);
        Assert.AreEqual("#E74C3C", player.Color);
    }

    [TestMethod]
    public void TwoPlayers_GetDifferentColors()
    {
        var state = new GameState();

        Player? first = state.AddPlayer("Alex");
        Player? second = state.AddPlayer("Maria");

        Assert.IsNotNull(first);
        Assert.IsNotNull(second);
        Assert.AreNotEqual(first.Color, second.Color);
    }

    [TestMethod]
    public void Point_KeepsPlayerColor()
    {
        var state = new GameState();
        Player? player = state.AddPlayer("Alex");

        GamePoint? point = state.AddPoint(player!.Id, 0.25f, 0.4f);

        Assert.IsNotNull(point);
        Assert.AreEqual(player.Color, point.Color);
    }

    [TestMethod]
    public void Point_BelongsToPlayer()
    {
        var state = new GameState();
        Player? player = state.AddPlayer("Alex");

        GamePoint? point = state.AddPoint(player!.Id, 0.5f, 0.5f);

        Assert.IsNotNull(point);
        Assert.AreEqual(player.Id, point.PlayerId);
    }

    [TestMethod]
    public void Points_RemainAfterOnePlayerLeaves()
    {
        var state = new GameState();
        Player? alex = state.AddPlayer("Alex");
        Player? maria = state.AddPlayer("Maria");
        state.AddPoint(alex!.Id, 0.1f, 0.1f);
        state.AddPoint(maria!.Id, 0.9f, 0.9f);

        state.RemovePlayer(alex.Id);

        Assert.AreEqual(2, state.GetPoints().Count);
    }

    [TestMethod]
    public void Points_RemainWhileOtherPlayersConnected()
    {
        var state = new GameState();
        Player? alex = state.AddPlayer("Alex");
        Player? maria = state.AddPlayer("Maria");
        state.AddPoint(alex!.Id, 0.2f, 0.2f);

        state.RemovePlayer(alex.Id);

        Assert.AreEqual(1, state.PlayerCount);
        Assert.AreEqual(1, state.GetPoints().Count);
        Assert.AreEqual("#E74C3C", state.GetPoints()[0].Color);
    }

    [TestMethod]
    public void Points_ClearedWhenLastPlayerLeaves()
    {
        var state = new GameState();
        Player? alex = state.AddPlayer("Alex");
        state.AddPoint(alex!.Id, 0.3f, 0.3f);

        state.RemovePlayer(alex.Id);

        Assert.AreEqual(0, state.PlayerCount);
        Assert.AreEqual(0, state.GetPoints().Count);
    }

    [TestMethod]
    public void NewSession_StartsEmptyWithFreshColors()
    {
        var state = new GameState();
        Player? alex = state.AddPlayer("Alex");
        state.AddPoint(alex!.Id, 0.4f, 0.4f);
        state.RemovePlayer(alex.Id);

        Player? ivan = state.AddPlayer("Ivan");

        Assert.IsNotNull(ivan);
        Assert.AreEqual(0, state.GetPoints().Count);
        Assert.AreEqual("#E74C3C", ivan.Color);
    }
}