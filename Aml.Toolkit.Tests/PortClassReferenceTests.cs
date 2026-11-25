using Aml.Engine.AmlObjects;
using Aml.Engine.AmlObjects.Extensions;
using Aml.Engine.CAEX;
using Aml.Engine.CAEX.Extensions;
using Aml.Toolkit.ViewModel;
using Xunit;

namespace Aml.Toolkit.Tests;

/// <summary>
///     The class of a port is shown with its ID, the tooltip shows the path of the class, because the path can be long.
///     This is the case in documents of AutomationML Edition 3, which reference the classes with their ID.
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
    public void Edition3_AnInterfaceShowsTheIdOfItsClass() =>
        Assert.Equal(PlugId, WithInterface("3.0", PlugId, n => n.ClassReference));

    [Fact]
    public void Edition3_AnInterfaceHasThePathOfItsClassAsToolTip() =>
        Assert.Equal("Interfaces/Plug", WithInterface("3.0", PlugId, n => n.ClassReferenceToolTip));

    [Fact]
    public void Edition3_AnInterfaceOfAnUnresolvableClass_HasTheReferenceAsToolTip() =>
        Assert.Equal("aaaaaaaa-0000-0000-0000-00000000ffff",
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
        Assert.Null(WithInterface("2.1", "Interfaces/Plug", n => n.ClassReferenceToolTip));
    }

    [Fact]
    public void Edition3_AnAliasIsNotPartOfTheShownId() =>
        Assert.Equal(PlugId, WithInterface("3.0", $"ext@{PlugId}", n => n.ClassReference));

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
    public void Edition3_APortShowsTheIdOfItsRole() =>
        Assert.Equal(AutomationMLStandardClasses.IdOf(PortPath),
            WithPort("3.0", p => ClassReferenceDisplay.RoleText(p, ClassReferenceDisplay.ShowsClassId(p.CAEXDocument(), true))));

    [Fact]
    public void Edition3_APortHasThePathOfItsRoleAsToolTip() =>
        Assert.Equal(PortPath,
            WithPort("3.0", p => ClassReferenceDisplay.RoleToolTip(p, ClassReferenceDisplay.ShowsClassId(p.CAEXDocument(), true))));

    [Fact]
    public void Edition3_TheElementIsAPort() =>
        Assert.True(WithPort("3.0", p => new AMLPort(p.Node).IsPort));

    [Fact]
    public void Edition2_APortShowsTheNameOfItsRole()
    {
        Assert.Equal("Port", WithPort("2.1", p => ClassReferenceDisplay.RoleText(p,
            ClassReferenceDisplay.ShowsClassId(p.CAEXDocument(), true))));
        Assert.Null(WithPort("2.1", p => ClassReferenceDisplay.RoleToolTip(p,
            ClassReferenceDisplay.ShowsClassId(p.CAEXDocument(), true))));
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
            var showId = ClassReferenceDisplay.ShowsClassId(document, new AMLPort(element.Node).IsPort);

            Assert.False(showId);
            Assert.Equal("Resource", ClassReferenceDisplay.RoleText(element, showId));
            Assert.Equal($"ID: {other.ID}", ClassReferenceDisplay.RoleToolTip(element, showId));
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
