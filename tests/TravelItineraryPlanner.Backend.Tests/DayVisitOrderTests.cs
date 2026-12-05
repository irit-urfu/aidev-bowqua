using NUnit.Framework;
using TravelItineraryPlanner.Backend.DayPlanning;

namespace TravelItineraryPlanner.Backend.Tests;

public class DayVisitOrderTests
{
    [Test]
    [Category("Acceptance")]
    public void GenerationFindsGlobalMinimumInDirectedMatrix()
    {
        var result = DayVisitOrder.ForGeneration(["C", "A", "B"], DirectedExample());

        Assert.That(result, Is.EqualTo(new[] { "B", "A", "C" }));
    }

    [Test]
    [Category("Acceptance")]
    public void EditorKeepsManualOrderAfterGeneration()
    {
        var generated = DayVisitOrder.ForGeneration(["C", "A", "B"], DirectedExample());
        string[] manualOrder = ["C", "B", "A"];
        var edited = DayVisitOrder.ForEditing(manualOrder);
        manualOrder[0] = "D";

        Assert.That(generated, Is.EqualTo(new[] { "B", "A", "C" }));
        Assert.That(edited, Is.EqualTo(new[] { "C", "B", "A" }));
    }

    [Test]
    [Category("Acceptance")]
    public void EqualCostsUseOrdinalOrder()
    {
        string[] ids = ["a", "B", "A"];

        var result = DayVisitOrder.ForGeneration(ids, CompleteMatrix(ids, 1));

        Assert.That(result, Is.EqualTo(new[] { "A", "B", "a" }));
    }

    [TestCase(true)]
    [TestCase(false)]
    [Category("Acceptance")]
    public void GenerationUsesOnlyReachableTransitions(bool fullPathExists)
    {
        string[] ids = ["A", "B", "C"];
        var matrix = CompleteMatrix(ids, null);
        matrix[("B", "A")] = 0;
        if (fullPathExists)
        {
            matrix[("A", "C")] = 1;
        }

        var result = DayVisitOrder.ForGeneration(ids, matrix);

        if (fullPathExists)
        {
            Assert.That(result, Is.EqualTo(new[] { "B", "A", "C" }));
        }
        else
        {
            Assert.That(result, Is.Null);
        }
    }

    [TestCase(0)]
    [TestCase(1)]
    public void DayWithAtMostOneVisitNeedsNoTransitions(int count)
    {
        string[] ids = count == 0 ? [] : ["museum"];

        var result = DayVisitOrder.ForGeneration(ids, CompleteMatrix(ids, null));

        Assert.That(result, Is.EqualTo(ids));
    }

    [Test]
    public void FiveVisitsUseTotalsLargerThanInt()
    {
        string[] ids = ["E", "D", "C", "B", "A"];
        var matrix = CompleteMatrix(ids, 2);
        matrix[("A", "B")] = int.MaxValue;

        var result = DayVisitOrder.ForGeneration(ids, matrix);

        Assert.That(result, Is.EqualTo(new[] { "A", "C", "B", "D", "E" }));
    }

    [TestCase("A", "B", "C", "D", "E", "F")]
    [TestCase("A", "A")]
    [TestCase("A", "")]
    public void InvalidVisitIdsAreRejectedInBothModes(params string[] ids)
    {
        var matrix = CompleteMatrix(ids, 1);

        Assert.That(() => DayVisitOrder.ForGeneration(ids, matrix), Throws.TypeOf<ArgumentException>());
        Assert.That(() => DayVisitOrder.ForEditing(ids), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void IncompleteMatrixIsRejected()
    {
        var matrix = CompleteMatrix(["A", "B"], 1);
        matrix.Remove(("B", "A"));

        Assert.That(() => DayVisitOrder.ForGeneration(["A", "B"], matrix), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void NegativeDurationIsRejected()
    {
        var matrix = CompleteMatrix(["A", "B"], 1);
        matrix[("A", "B")] = -1;

        Assert.That(() => DayVisitOrder.ForGeneration(["A", "B"], matrix), Throws.TypeOf<ArgumentException>());
    }

    private static Dictionary<(string From, string To), int?> DirectedExample()
    {
        return new Dictionary<(string From, string To), int?>
        {
            [("A", "B")] = 15, [("A", "C")] = 11,
            [("B", "A")] = 5,  [("B", "C")] = 3,
            [("C", "A")] = 15, [("C", "B")] = 14
        };
    }

    private static Dictionary<(string From, string To), int?> CompleteMatrix(
        IReadOnlyList<string> ids, int? seconds)
    {
        var matrix = new Dictionary<(string From, string To), int?>();
        foreach (var from in ids)
        {
            foreach (var to in ids)
            {
                if (from != to)
                {
                    matrix[(from, to)] = seconds;
                }
            }
        }

        return matrix;
    }
}
