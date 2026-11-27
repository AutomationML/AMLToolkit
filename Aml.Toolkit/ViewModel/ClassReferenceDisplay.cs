using Aml.Engine.AmlObjects;
using Aml.Engine.CAEX;
using Aml.Engine.CAEX.Extensions;
using System.Linq;

namespace Aml.Toolkit.ViewModel;

/// <summary>
///     The text of class and role references, as the tree view shows them. Every reference is shown in the same way,
///     whatever the referencing object is: the tree view shows the name of the class, the tooltip shows the path of the
///     class and, in a document of AutomationML Edition 3, which references the classes with their ID, the ID.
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

        if (ClassReferences.UsesIdReferences(document) && !reference.Contains(CAEXPathBuilder.ObjectSeparator))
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
    ///     Gets the tooltip for a stored class reference: the path of the class and, if the reference is an ID, the ID
    ///     in the form <c>Lib/Class (ID: ...)</c>. If an ID can not be resolved to a path, only the ID is shown. A
    ///     reference, which is stored as a path, shows the path only, also in a document with ID references. The
    ///     tooltip is <c>null</c> for an empty reference.
    /// </summary>
    /// <param name="document">The document, which contains the reference.</param>
    /// <param name="reference">The stored class reference.</param>
    public static string ToolTip(CAEXDocument document, string reference)
    {
        if (string.IsNullOrEmpty(reference))
        {
            return null;
        }

        var path = PathOf(document, reference);
        if (!ClassReferences.UsesIdReferences(document) || reference.Contains(CAEXPathBuilder.ObjectSeparator))
        {
            return path;
        }

        var id = IdOf(reference);
        return path == reference ? $"ID: {id}" : $"{path} (ID: {id})";
    }

    /// <summary>
    ///     Gets the text, which shows the roles of an object: the names of the role classes.
    /// </summary>
    /// <param name="systemUnitClass">The object.</param>
    public static string RoleText(SystemUnitClassType systemUnitClass)
    {
        var document = systemUnitClass.CAEXDocument();
        var refs = systemUnitClass.RoleReferences.Select(r =>
                r.RoleReference != null ? ClassName(document, r.RoleReference) : "")
            .Distinct();

        return string.Join(", ", refs);
    }

    /// <summary>
    ///     Gets the tooltip of the roles of an object: the <see cref="ToolTip" /> of each role reference, separated
    ///     by commas. It is <c>null</c>, if the object has no role.
    /// </summary>
    /// <param name="systemUnitClass">The object.</param>
    public static string RoleToolTip(SystemUnitClassType systemUnitClass)
    {
        var document = systemUnitClass.CAEXDocument();
        var toolTips = systemUnitClass.RoleReferences.Select(r => ToolTip(document, r.RoleReference))
            .Where(t => t != null).Distinct().ToList();

        return toolTips.Count == 0 ? null : string.Join(", ", toolTips);
    }
}
