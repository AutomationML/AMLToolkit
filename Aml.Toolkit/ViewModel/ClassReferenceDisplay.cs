using Aml.Engine.AmlObjects;
using Aml.Engine.CAEX;
using Aml.Engine.CAEX.Extensions;
using System.Linq;

namespace Aml.Toolkit.ViewModel;

/// <summary>
///     The text of class and role references, as the tree view shows them. In a document of AutomationML Edition 3 the
///     classes are referenced with their ID. The tree view shows the name of the class and the ID as the tooltip.
///     A port shows the ID of the class and the path of the class as the tooltip, because the path can be long.
/// </summary>
public static class ClassReferenceDisplay
{
    /// <summary>
    ///     Gets the name of the class, which is identified by a class reference. In documents with ID references the
    ///     class is resolved by its ID; otherwise the name is the last part of the path. If an ID can not be resolved,
    ///     the reference is returned as it is.
    /// </summary>
    /// <param name="document">The document, which contains the reference.</param>
    /// <param name="reference">The stored class reference (path or ID).</param>
    public static string ClassName(CAEXDocument document, string reference)
    {
        if (string.IsNullOrEmpty(reference))
        {
            return reference;
        }

        if (ClassReferences.UsesIdReferences(document))
        {
            return ClassReferences.Find(document, reference)?.Name ?? reference;
        }

        return CAEXPathBuilder.NormalizePath(reference.Split('/').Last(), out _, document.Schema);
    }

    /// <summary>
    ///     Gets the ID of the class from a stored reference; the alias of an external document is not part of the ID.
    /// </summary>
    /// <param name="reference">The stored class reference.</param>
    public static string IdOf(string reference) =>
        string.IsNullOrEmpty(reference) ? reference : CAEXPathBuilder.RemoveAlias(reference);

    /// <summary>
    ///     Gets the path of the class, which is identified by a stored reference, with the alias if the class is
    ///     defined in an external document. If the class can not be found, the path of an AutomationML standard
    ///     class is returned, if the reference is its ID; otherwise the reference is returned.
    /// </summary>
    /// <param name="document">The document, which contains the reference.</param>
    /// <param name="reference">The stored class reference.</param>
    public static string PathOf(CAEXDocument document, string reference)
    {
        if (string.IsNullOrEmpty(reference) || document == null)
        {
            return reference;
        }

        var alias = CAEXPathBuilder.AliasFromReference(reference, document.Schema);
        if (ClassReferences.Find(document, reference) is { } referenced)
        {
            return ClassReferenceWithAlias.ClassReference(referenced.CAEXPath(), alias);
        }

        // an AutomationML standard class is known by its ID, also if its library is not part of the document
        var standardPath = AutomationMLStandardClasses.PathOf(reference);
        return standardPath != null ? ClassReferenceWithAlias.ClassReference(standardPath, alias) : reference;
    }

    /// <summary>
    ///     Gets the tooltip for a stored class reference: the ID, if the references of the document are IDs, otherwise
    ///     <c>null</c>.
    /// </summary>
    /// <param name="document">The document, which contains the reference.</param>
    /// <param name="reference">The stored class reference.</param>
    public static string ToolTip(CAEXDocument document, string reference) =>
        !string.IsNullOrEmpty(reference) && ClassReferences.UsesIdReferences(document)
            ? $"ID: {reference}"
            : null;

    /// <summary>
    ///     Determines, if the class of an object is shown with its ID: the object is a port (an interface or an
    ///     element with the role Port) in a document, which references the classes with their ID.
    /// </summary>
    /// <param name="document">The document of the object.</param>
    /// <param name="isPort">Tells, if the object is a port.</param>
    public static bool ShowsClassId(CAEXDocument document, bool isPort) =>
        isPort && ClassReferences.UsesIdReferences(document);

    /// <summary>
    ///     Gets the text, which shows the roles of an object.
    /// </summary>
    /// <param name="systemUnitClass">The object.</param>
    /// <param name="showId">Tells, if the IDs of the roles are shown instead of their names.</param>
    public static string RoleText(SystemUnitClassType systemUnitClass, bool showId)
    {
        var document = systemUnitClass.CAEXDocument();
        var refs = systemUnitClass.RoleReferences.Select(r =>
                r.RoleReference != null
                    ? showId ? IdOf(r.RoleReference) : ClassName(document, r.RoleReference)
                    : "")
            .Distinct();

        return string.Join(", ", refs);
    }

    /// <summary>
    ///     Gets the tooltip of the roles of an object: the paths, if the IDs are shown, otherwise the stored IDs. It is
    ///     <c>null</c>, if the roles are not referenced with their IDs.
    /// </summary>
    /// <param name="systemUnitClass">The object.</param>
    /// <param name="showId">Tells, if the IDs of the roles are shown instead of their names.</param>
    public static string RoleToolTip(SystemUnitClassType systemUnitClass, bool showId)
    {
        var document = systemUnitClass.CAEXDocument();
        if (showId)
        {
            var paths = systemUnitClass.RoleReferences.Select(r => r.RoleReference)
                .Where(r => !string.IsNullOrEmpty(r)).Select(r => PathOf(document, r)).Distinct().ToList();
            return paths.Count == 0 ? null : string.Join(", ", paths);
        }

        var ids = systemUnitClass.RoleReferences.Select(r => r.RoleReference)
            .Where(r => ToolTip(document, r) != null).Distinct().ToList();
        return ids.Count == 0 ? null : $"ID: {string.Join(", ", ids)}";
    }
}
