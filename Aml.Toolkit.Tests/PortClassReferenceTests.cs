using Aml.Engine.AmlObjects;
using Aml.Engine.AmlObjects.Extensions;
using Aml.Engine.CAEX;
using Aml.Engine.CAEX.Extensions;
using Aml.Toolkit.ViewModel;
using System.Linq;
using Xunit;

namespace Aml.Toolkit.Tests;

/// <summary>
///     The class of an interface and the role of a port are shown like every other class reference: the tree view
///     shows the name of the class, the tooltip shows the path of the class and, in documents of AutomationML
///     Edition 3, which reference the classes with their ID, the ID.
/// </summary>
public sealed class PortClassReferenceTests
{
    private const string PlugId = "aaaaaaaa-0000-0000-0000-000000000011";
    private const string PortPath = AutomationMLBaseRoleClassLib.Port;

    private static CAEXDocument NewDocument(string automationMLVersion)
    {
        var document = CAEXDocument.New_CAEXDocument();
        document.CAEXFile.AMLFile().AutomationMLVersion = automationMLVersion;
        document.CAEXFile.InterfaceClassLib.Append("Interfaces").InterfaceClass.Append("Plug").ID = PlugId;
        return document;
    }

    // the role class of a port in the standard library, with the standard ID
    private static void DefinePortRole(CAEXDocument document)
    {
        var library = document.CAEXFile.RoleClassLib.Append(AutomationMLBaseRoleClassLib.AutomationMLBaseRoleClassLibName);
        var baseRole = library.RoleClass.Append("AutomationMLBaseRole");
        baseRole.ID = AutomationMLStandardClasses.IdOf(AutomationMLBaseRoleClassLib.AutomationMLBaseRole);
        var port = baseRole.RoleClass.Append("Port");
        port.ID = AutomationMLStandardClasses.IdOf(PortPath);
        port.RefBaseClassPath = baseRole.ID;
    }

    private static T WithInterface<T>(string automationMLVersion, string reference,
        System.Func<AMLNodeWithClassReference, T> read)
    {
        var document = NewDocument(automationMLVersion);
        try
        {
            var element = document.CAEXFile.InstanceHierarchy.Append("Plant").InternalElement.Append("E1");
            var port = element.ExternalInterface.Append("P1");
            port.RefBaseClassPath = reference;

            return read(new AMLNodeWithClassReference(null, port.Node, false));
        }
        finally
        {
            document.Unload();
        }
    }

    [Fact]
    public void Edition3_AnInterfaceShowsTheNameOfItsClass() =>
        Assert.Equal("Plug", WithInterface("3.0", PlugId, n => n.ClassReference));

    [Fact]
    public void Edition3_AnInterfaceHasThePathAndTheIdOfItsClassAsToolTip() =>
        Assert.Equal($"Interfaces/Plug (ID: {PlugId})", WithInterface("3.0", PlugId, n => n.ClassReferenceToolTip));

    [Fact]
    public void Edition3_AnInterfaceOfAnUnresolvableClass_HasTheIdAsToolTip() =>
        Assert.Equal("ID: aaaaaaaa-0000-0000-0000-00000000ffff",
            WithInterface("3.0", "aaaaaaaa-0000-0000-0000-00000000ffff", n => n.ClassReferenceToolTip));

    [Fact]
    public void Edition3_AnInterfaceWithoutClass_ShowsNothing()
    {
        Assert.Null(WithInterface("3.0", "", n => n.ClassReference));
        Assert.Null(WithInterface("3.0", "", n => n.ClassReferenceToolTip));
    }

    [Fact]
    public void Edition2_AnInterfaceShowsTheNameOfItsClass()
    {
        Assert.Equal("Plug", WithInterface("2.1", "Interfaces/Plug", n => n.ClassReference));
        Assert.Equal("Interfaces/Plug", WithInterface("2.1", "Interfaces/Plug", n => n.ClassReferenceToolTip));
    }

    [Fact]
    public void Edition3_AnAliasIsNotPartOfTheIdInTheToolTip() =>
        Assert.Equal($"ID: {PlugId}", WithInterface("3.0", $"ext@{PlugId}", n => n.ClassReferenceToolTip));

    private static T WithPort<T>(string automationMLVersion, System.Func<InternalElementType, T> read)
    {
        var document = NewDocument(automationMLVersion);
        try
        {
            if (automationMLVersion == "3.0")
            {
                DefinePortRole(document);
            }

            var port = AMLPort.Create(document, "P1");
            _ = document.CAEXFile.InstanceHierarchy.Append("Plant").InternalElement.Insert(port, false);

            return read(port);
        }
        finally
        {
            document.Unload();
        }
    }

    [Fact]
    public void Edition3_APortShowsTheNameOfItsRole() =>
        Assert.Equal("Port", WithPort("3.0", ClassReferenceDisplay.RoleText));

    [Fact]
    public void Edition3_APortHasThePathAndTheIdOfItsRoleAsToolTip() =>
        Assert.Equal($"{PortPath} (ID: {AutomationMLStandardClasses.IdOf(PortPath)})",
            WithPort("3.0", ClassReferenceDisplay.RoleToolTip));

    // a reference, which is stored as a path in a document with ID references, has no ID to show
    [Fact]
    public void Edition3_ARoleReferencedByPath_HasThePathOnlyAsToolTip()
    {
        var document = NewDocument("3.0");
        try
        {
            DefinePortRole(document);
            var port = AMLPort.Create(document, "P1");
            _ = document.CAEXFile.InstanceHierarchy.Append("Plant").InternalElement.Insert(port, false);
            port.RoleRequirements.First().RefBaseRoleClassPath = PortPath;

            Assert.Equal("Port", ClassReferenceDisplay.RoleText(port));
            Assert.Equal(PortPath, ClassReferenceDisplay.RoleToolTip(port));
        }
        finally
        {
            document.Unload();
        }
    }

    [Fact]
    public void Edition3_TheElementIsAPort() =>
        Assert.True(WithPort("3.0", p => new AMLPort(p.Node).IsPort));

    [Fact]
    public void Edition2_APortShowsTheNameOfItsRole()
    {
        Assert.Equal("Port", WithPort("2.1", ClassReferenceDisplay.RoleText));
        Assert.Equal(PortPath, WithPort("2.1", ClassReferenceDisplay.RoleToolTip));
    }

    [Fact]
    public void Edition3_AnElementWhichIsNoPort_ShowsTheNameOfItsRole()
    {
        var document = NewDocument("3.0");
        try
        {
            DefinePortRole(document);
            var roles = document.CAEXFile.RoleClassLib["AutomationMLBaseRoleClassLib"];
            var other = roles.RoleClass["AutomationMLBaseRole"].RoleClass.Append("Resource");
            other.ID = "aaaaaaaa-0000-0000-0000-000000000021";
            other.RefBaseClassPath = roles.RoleClass["AutomationMLBaseRole"].ID;
            var element = document.CAEXFile.InstanceHierarchy.Append("Plant").InternalElement.Append("E1");
            element.RoleRequirements.Append().RefBaseRoleClassPath = other.ID;

            Assert.Equal("Resource", ClassReferenceDisplay.RoleText(element));
            Assert.Equal($"AutomationMLBaseRoleClassLib/AutomationMLBaseRole/Resource (ID: {other.ID})",
                ClassReferenceDisplay.RoleToolTip(element));
        }
        finally
        {
            document.Unload();
        }
    }

    [Fact]
    public void AnElementWithoutRole_HasNoRoleToolTip()
    {
        var document = NewDocument("3.0");
        try
        {
            var element = document.CAEXFile.InstanceHierarchy.Append("Plant").InternalElement.Append("E1");

            Assert.Equal("", ClassReferenceDisplay.RoleText(element));
            Assert.Null(ClassReferenceDisplay.RoleToolTip(element));
        }
        finally
        {
            document.Unload();
        }
    }

    [Fact]
    public void PathOf_AnExternalClass_HasTheAlias()
    {
        var document = NewDocument("3.0");
        try
        {
            Assert.Equal("ext@Some/Path", ClassReferenceDisplay.PathOf(document, "ext@Some/Path"));
            Assert.Equal("Interfaces/Plug", ClassReferenceDisplay.PathOf(document, PlugId));
            Assert.Equal("Interfaces/Plug", ClassReferenceDisplay.PathOf(document, "Interfaces/Plug"));
        }
        finally
        {
            document.Unload();
        }
    }
}
