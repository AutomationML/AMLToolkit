using Aml.Engine.AmlObjects;
using Aml.Engine.AmlObjects.Extensions;
using Aml.Engine.CAEX;
using Aml.Toolkit.ViewModel;
using System.Linq;
using Xunit;

namespace Aml.Toolkit.Tests;

/// <summary>
///     Tests the AssociatedFacet attribute of a group in the tree view: the facet is referenced with its ID in an
///     Edition 3 document, the tree shows the name of the facet and the ID as the tooltip.
/// </summary>
public sealed class AssociatedFacetNodeTests
{
    private static (string Value, string ToolTip) AttributeNode(string automationMLVersion, System.Action<AMLGroup, AMLFacet> associate)
    {
        var document = CAEXDocument.New_CAEXDocument();
        try
        {
            document.CAEXFile.AMLFile().AutomationMLVersion = automationMLVersion;
            var station = document.CAEXFile.InstanceHierarchy.Append("Plant").InternalElement.Append("Station");
            var group = station.AMLSystemUnitClass().AddGroup("MechanicsGroup");
            var robot = station.InternalElement.Append("Robot");
            var facet = robot.AMLSystemUnitClass().AddFacet("Mechanics");
            _ = group.Insert(robot.CreateMirror());
            associate(group, facet);

            var attribute = group.Attribute.First(a => a.Name == AutomationMLBaseAttributeTypeLib.AssociatedFacetAttribute);
            var node = new AMLNodeAttribute(null, attribute.Node, false);
            return (node.AttributeValue, node.AttributeValueToolTip);
        }
        finally
        {
            document.Unload();
        }
    }

    [Fact]
    public void Edition3_ShowsTheNameOfTheFacet_AndTheIDAsToolTip()
    {
        string id = null;
        var (value, toolTip) = AttributeNode("3.0", (group, facet) =>
        {
            group.SetAssociatedFacet(facet);
            id = facet.ID;
        });

        Assert.Equal("Mechanics", value);
        Assert.Equal($"AssociatedFacet: {id}", toolTip);
    }

    [Fact]
    public void Edition2_ShowsTheName_WithoutToolTip()
    {
        var (value, toolTip) = AttributeNode("2.1", (group, _) => group.AssociateFacet("Mechanics"));

        Assert.Equal("Mechanics", value);
        Assert.Null(toolTip);
    }

    [Fact]
    public void AnUnknownFacet_ShowsTheStoredValue()
    {
        var (value, toolTip) = AttributeNode("3.0", (group, _) => group.AssociatedFacet = "aaaaaaaa-0000-0000-0000-00000000ffff");

        Assert.Equal("aaaaaaaa-0000-0000-0000-00000000ffff", value);
        Assert.Null(toolTip);
    }
}
