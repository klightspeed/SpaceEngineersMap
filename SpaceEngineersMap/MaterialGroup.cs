using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace SpaceEngineersMap;

public class MaterialGroup
{
    public string? Name { get; set; }
    public byte? Value { get; set; }
    public List<Rule> Rules { get; set; } = [];

    public static MaterialGroup FromXML(XElement el)
    {
        return new MaterialGroup
        {
            Name = el.Attribute("Name")?.Value,
            Value = el.Attribute("Value")?.Value is string s ? byte.Parse(s) : null,
            Rules = [.. el.Elements("Rule").Select(e => Rule.FromXML(e))]
        };
    }

    public static Dictionary<string, List<MaterialGroup>> LoadMaterialGroups(string planetdefsfile)
    {
        var xdoc = XDocument.Load(planetdefsfile);

        return
            xdoc.Root
               ?.Elements("Definition")
                .FirstOrDefault(d => d.Element("Id")?.Element("SubtypeId")?.Value == "EarthLike")
               ?.Element("ComplexMaterials")
               ?.Elements("MaterialGroup")
                .GroupBy(e => e.Attribute("Value")?.Value)
                .Where(g => g.Key != null)
                .ToDictionary(g => g.Key!, g => g.Select(e => FromXML(e)).ToList()) ?? [];
    }
}
