using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniHttpServer.ORM;

namespace MiniHttpServer.ORM.UnitTests;

[TestClass]
public class SqlBuilderTests
{
    [TestMethod]
    public void EscapeIdentifier_ValidName_ReturnsIt()
        => Assert.AreEqual("Cards", SqlBuilder.EscapeIdentifier("Cards"));

    [TestMethod]
    public void EscapeIdentifier_AllowsUnderscoresAndDigits()
        => Assert.AreEqual("my_table_2", SqlBuilder.EscapeIdentifier("my_table_2"));

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("table name")]
    [DataRow("table;DROP")]
    [DataRow("1starts_with_digit")]
    public void EscapeIdentifier_InvalidName_Throws(string bad)
        => Assert.ThrowsExactly<ArgumentException>(() => SqlBuilder.EscapeIdentifier(bad));

    [TestMethod]
    public void BuildSelect_ReturnsStarFromTable()
        => Assert.AreEqual("SELECT * FROM Cards", SqlBuilder.BuildSelect("Cards"));

    [TestMethod]
    public void BuildSelectById_AddsWhereId()
        => Assert.AreEqual("SELECT * FROM Cards WHERE Id = @Id", SqlBuilder.BuildSelectById("Cards"));

    [TestMethod]
    public void BuildInsert_BuildsColumnsAndParameters()
    {
        string sql = SqlBuilder.BuildInsert("Cards", new List<string> { "Name", "ManaCost" });
        Assert.AreEqual("INSERT INTO Cards (Name, ManaCost) VALUES (@Name, @ManaCost)", sql);
    }

    [TestMethod]
    public void BuildInsert_EmptyColumns_Throws()
        => Assert.ThrowsExactly<ArgumentException>(() => SqlBuilder.BuildInsert("Cards", Array.Empty<string>()));

    [TestMethod]
    public void BuildUpdate_BuildsAssignmentsAndWhereId()
    {
        string sql = SqlBuilder.BuildUpdate("Cards", new List<string> { "Name", "ManaCost" });
        Assert.AreEqual("UPDATE Cards SET Name = @Name, ManaCost = @ManaCost WHERE Id = @Id", sql);
    }

    [TestMethod]
    public void BuildUpdate_WithIdColumn_Throws()
        => Assert.ThrowsExactly<ArgumentException>(() => SqlBuilder.BuildUpdate("Cards", new List<string> { "Id", "Name" }));

    [TestMethod]
    public void BuildDelete_ReturnsWhereId()
        => Assert.AreEqual("DELETE FROM Cards WHERE Id = @Id", SqlBuilder.BuildDelete("Cards"));

    [TestMethod]
    public void BuildSelect_SqlInjectionAttempt_Throws()
        => Assert.ThrowsExactly<ArgumentException>(() => SqlBuilder.BuildSelect("Cards; DROP TABLE x"));
}