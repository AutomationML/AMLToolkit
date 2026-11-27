using Aml.Engine.AmlObjects.Extensions;
using Aml.Engine.CAEX;
using Aml.Toolkit.ViewModel;
using Xunit;

namespace Aml.Toolkit.Tests;

/// <summary>
///     Tests the class reference, which is shown in the tree view of the toolkit: the name of the class is shown, also
///     if the reference is stored as ID. The tooltip shows the path of the class and the stored ID.
/// </summary>
public sealed class ClassReferenceNodeTests
{
    private const string GripperId = "aaaaaaaa-0000-0000-0000-000000000001";

    private static string ClassReferenceOfElement(string automationMLVersion, string reference) =>
        Node(automationMLVersion, reference, n => n.ClassReference);

    private static string ToolTipOfElement(string automationMLVersion, string reference) =>
        Node(automationMLVersion, reference, n => n.ClassReferenceToolTip);

    private static string Node(string automationMLVersion, string reference,
        System.Func<AMLNodeWithClassReference, string> read)
    {
        var document = CAEXDocument.New_CAEXDocument();
        try
        {
            document.CAEXFile.AMLFile().AutomationMLVersion = automationMLVersion;
            document.CAEXFile.SystemUnitClassLib.Append("Units").SystemUnitClass.Append("Gripper").ID = GripperId;
            var element = document.CAEXFile.InstanceHierarchy.Append("Plant").InternalElement.Append("G1");
            element.RefBaseSystemUnitPath = reference;

            return read(new AMLNodeWithClassReference(null, element.Node, false));
        }
        finally
        {
            document.Unload();
        }
    }

    [Fact]
    public void Edition3_IdReference_ShowsTheClassName() =>
        Assert.Equal("Gripper", ClassReferenceOfElement("3.0", GripperId));

    [Fact]
    public void Edition3_UnresolvableId_ShowsTheReference() =>
        Assert.Equal("aaaaaaaa-0000-0000-0000-00000000ffff",
            ClassReferenceOfElement("3.0", "aaaaaaaa-0000-0000-0000-00000000ffff"));

    [Fact]
    public void Edition2_PathReference_ShowsTheClassName() =>
        Assert.Equal("Gripper", ClassReferenceOfElement("2.1", "Units/Gripper"));

    [Fact]
    public void Edition3_IdReference_HasThePathAndTheIdAsToolTip() =>
        Assert.Equal($"Units/Gripper (ID: {GripperId})", ToolTipOfElement("3.0", GripperId));

    [Fact]
    public void Edition3_UnresolvableId_HasTheIdAsToolTip() =>
        Assert.Equal("ID: aaaaaaaa-0000-0000-0000-00000000ffff",
            ToolTipOfElement("3.0", "aaaaaaaa-0000-0000-0000-00000000ffff"));

    [Fact]
    public void Edition3_NoReference_HasNoToolTip() =>
        Assert.Null(ToolTipOfElement("3.0", ""));

    [Fact]
    public void Edition2_PathReference_HasThePathAsToolTip() =>
        Assert.Equal("Units/Gripper", ToolTipOfElement("2.1", "Units/Gripper"));

    [Fact]
    public void Node_HasTheIdOfTheObjectAsToolTip()
    {
        var document = CAEXDocument.New_CAEXDocument();
        try
        {
            var element = document.CAEXFile.InstanceHierarchy.Append("Plant").InternalElement.Append("G1");
            element.ID = GripperId;

            Assert.Equal($"ID: {GripperId}", new AMLNodeViewModel(null, element.Node, false).IDToolTip);
        }
        finally
        {
            document.Unload();
        }
    }

    [Fact]
    public void Node_WithoutId_HasNoToolTip()
    {
        var document = CAEXDocument.New_CAEXDocument();
        try
        {
            var library = document.CAEXFile.RoleClassLib.Append("Roles");
            library.ID = string.Empty;

            Assert.Null(new AMLNodeViewModel(null, library.Node, false).IDToolTip);
        }
        finally
        {
            document.Unload();
        }
    }
}
