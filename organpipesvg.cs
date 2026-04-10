using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;

public class OrganPipeGenerator
{
    private Dictionary<string, object> _pipe_params;
    private XNamespace ns = "http://www.w3.org/2000/svg";
    
    public double max_x_offset;
    public double x_offset;
    public double y_offset;
    public XDocument document;
    public double canvas_length;
    public double unit_conversion;

    // Wordt in Python global gebruikt, hier als property toegevoegd voor 1:1 compatibiliteit
    public bool debug { get; set; } = false; 
    public List<Dictionary<string, object>> parts_table;

    public OrganPipeGenerator(
        double width, double length, double foot_height, double wall_thickness,
        double leather_thickness, double depth, double mouth_height,
        double object_spacing, string label, double frequency,
        string document_unit, double document_width, double document_height,
        bool fill_canvas, bool no_ears, bool round_handle, double handle_dia, int pipe_number)
    {
        _pipe_params = new Dictionary<string, object>
        {
            { "width", width },
            { "length", length },
            { "foot_height", foot_height },
            { "wall_thickness", wall_thickness },
            { "leather_thickness", leather_thickness },
            { "depth", depth },
            { "mouth_height", mouth_height },
            { "object_spacing", object_spacing },
            { "label", label },
            { "frequency", frequency },
            { "document_unit", document_unit },
            { "document_width", document_width },
            { "document_height", document_height },
            { "fill_canvas", fill_canvas },
            { "no_ears", no_ears },
            { "round_tuning_handle", round_handle },
            { "handle_dia", handle_dia },
            { "pipe_number", pipe_number }
        };

        this.max_x_offset = 0;
        this.x_offset = 0;
        this.y_offset = 0;
        this.document = null;
        this.canvas_length = 0;
        this.unit_conversion = convert_to(this.document_unit, "1.0mm");
    }

    #region Properties
    public double width 
    { 
        get => (double)_pipe_params["width"] * unit_conversion; 
        set => _pipe_params["width"] = value; 
    }
    public double length 
    { 
        get => (double)_pipe_params["length"] * unit_conversion; 
        set => _pipe_params["length"] = value; 
    }
    public double foot_height 
    { 
        get => (double)_pipe_params["foot_height"] * unit_conversion; 
        set => _pipe_params["foot_height"] = value; 
    }
    public double wall_thickness 
    { 
        get => (double)_pipe_params["wall_thickness"] * unit_conversion; 
        set => _pipe_params["wall_thickness"] = value; 
    }
    public double leather_thickness 
    { 
        get => (double)_pipe_params["leather_thickness"] * unit_conversion; 
        set => _pipe_params["leather_thickness"] = value; 
    }
    public double depth 
    { 
        get => (double)_pipe_params["depth"] * unit_conversion; 
        set => _pipe_params["depth"] = value; 
    }
    public double mouth_height 
    { 
        get => (double)_pipe_params["mouth_height"] * unit_conversion; 
        set => _pipe_params["mouth_height"] = value; 
    }
    public double object_spacing 
    { 
        get => (double)_pipe_params["object_spacing"] * unit_conversion; 
        set => _pipe_params["object_spacing"] = value; 
    }
    public string label 
    { 
        get => (string)_pipe_params["label"]; 
        set => _pipe_params["label"] = value; 
    }
    public double frequency 
    { 
        get => (double)_pipe_params["frequency"]; 
        set => _pipe_params["frequency"] = value; 
    }
    public string document_unit 
    { 
        get => (string)_pipe_params["document_unit"]; 
        set 
        { 
            _pipe_params["document_unit"] = value; 
            unit_conversion = convert_to(this.document_unit, "1.0mm"); 
        }
    }
    public bool fill_canvas 
    { 
        get => (bool)_pipe_params["fill_canvas"]; 
        set => _pipe_params["fill_canvas"] = value; 
    }
    public bool no_ears 
    { 
        get => (bool)_pipe_params["no_ears"]; 
        set => _pipe_params["no_ears"] = value; 
    }
    public int pipe_number 
    { 
        get => (int)_pipe_params["pipe_number"]; 
        set => _pipe_params["pipe_number"] = value; 
    }
    public bool round_handle 
    { 
        get => (bool)_pipe_params["round_tuning_handle"]; 
        set => _pipe_params["round_tuning_handle"] = value; 
    }
    public double handle_dia 
    { 
        get => (double)_pipe_params["handle_dia"]; 
        set => _pipe_params["handle_dia"] = value; 
    }
    #endregion

    public void set_parameters(Dictionary<string, object> kwargs)
    {
        foreach (var kvp in kwargs)
        {
            PropertyInfo prop = this.GetType().GetProperty(kvp.Key, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(this, kvp.Value);
            }
        }
    }

    public double convert_to(string target_unit, string size_string)
    {
        var scaling_factors = new Dictionary<string, double>
        {
            { "px", 1.0 }, { "mm", 3.7795275590551 }, { "cm", 37.795275590551 },
            { "in", 96.0 }, { "m", 3779.5275590551 }, { "pt", 1.3333333333333 },
            { "pc", 16.0 }, { "em", 16.0 }
        };

        string source_unit = size_string.Substring(size_string.Length - 2).ToLower();
        string value_str = size_string.Substring(0, size_string.Length - 2);

        if (scaling_factors.ContainsKey(source_unit))
        {
            double value = double.Parse(value_str, CultureInfo.InvariantCulture);
            double source_scaling_factor = scaling_factors[source_unit];
            double size_in_pixels = value * source_scaling_factor;

            if (scaling_factors.ContainsKey(target_unit.ToLower()))
            {
                double target_scaling_factor = scaling_factors[target_unit.ToLower()];
                return size_in_pixels / target_scaling_factor;
            }
            else
            {
                throw new ArgumentException($"Unsupported target unit: {target_unit}");
            }
        }
        else
        {
            throw new ArgumentException($"Unsupported source unit: {source_unit}");
        }
    }

    public XElement bbox(double x, double y, double xw, double yw, string lbl)
    {
        double spacing = this.object_spacing / 2;
        return new XElement(ns + "rect",
            new XAttribute("x", (x - spacing).ToString(CultureInfo.InvariantCulture)),
            new XAttribute("y", (y - spacing).ToString(CultureInfo.InvariantCulture)),
            new XAttribute("width", (xw + this.object_spacing).ToString(CultureInfo.InvariantCulture)),
            new XAttribute("height", (yw + this.object_spacing).ToString(CultureInfo.InvariantCulture)),
            new XAttribute("style", "fill:none;stroke:blue;stroke-width:0.25"),
            new XAttribute("id", lbl + "bbox")
        );
    }

    public double get_middle_x(XElement tspan_element)
    {
        // 1:1 Fallback in C#; zonder grafische context schatten we de breedte in o.b.v. string length.
        string text_content = tspan_element.Value;
        double estimated_width = text_content.Length * 3.0; // "12mm" font approximation
        return double.Parse(tspan_element.Attribute("x").Value, CultureInfo.InvariantCulture) + (estimated_width / 2.0);
    }

    public string translate_path(string path, double dx, double dy)
    {
        // In python worden de paden altijd met een absoluut 'M x y' commando gestart,
        // gevolgd door relatieve (kleine letter) commando's. We hoeven alleen M te vertalen.
        return Regex.Replace(path, @"M\s+([-\d.]+)\s+([-\d.]+)", match =>
        {
            double x = double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) + dx;
            double y = double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture) + dy;
            return $"M {x.ToString(CultureInfo.InvariantCulture)} {y.ToString(CultureInfo.InvariantCulture)}";
        });
    }

    public XElement translate(XElement group, double trans_x, double trans_y)
    {
        if (group.Attribute("x") != null)
            group.SetAttributeValue("x", (double.Parse(group.Attribute("x").Value, CultureInfo.InvariantCulture) + trans_x).ToString(CultureInfo.InvariantCulture));
        if (group.Attribute("y") != null)
            group.SetAttributeValue("y", (double.Parse(group.Attribute("y").Value, CultureInfo.InvariantCulture) + trans_y).ToString(CultureInfo.InvariantCulture));

        foreach (var child in group.Elements())
        {
            if (child.HasElements)
            {
                translate(child, trans_x, trans_y);
            }
            else
            {
                string tag = child.Name.LocalName;
                if (tag.EndsWith("circle") || tag.EndsWith("ellipse"))
                {
                    if (child.Attribute("cx") != null)
                        child.SetAttributeValue("cx", (double.Parse(child.Attribute("cx").Value, CultureInfo.InvariantCulture) + trans_x).ToString(CultureInfo.InvariantCulture));
                    if (child.Attribute("cy") != null)
                        child.SetAttributeValue("cy", (double.Parse(child.Attribute("cy").Value, CultureInfo.InvariantCulture) + trans_y).ToString(CultureInfo.InvariantCulture));
                }
                else if (tag.EndsWith("text") || tag.EndsWith("use"))
                {
                    if (child.Attribute("x") != null)
                        child.SetAttributeValue("x", (double.Parse(child.Attribute("x").Value, CultureInfo.InvariantCulture) + trans_x).ToString(CultureInfo.InvariantCulture));
                    if (child.Attribute("y") != null)
                        child.SetAttributeValue("y", (double.Parse(child.Attribute("y").Value, CultureInfo.InvariantCulture) + trans_y).ToString(CultureInfo.InvariantCulture));
                }
                else if (tag.EndsWith("path"))
                {
                    string path = child.Attribute("d").Value;
                    path = translate_path(path, trans_x, trans_y);
                    child.SetAttributeValue("d", path);
                }
                else
                {
                    if (child.Attribute("x") != null)
                        child.SetAttributeValue("x", (double.Parse(child.Attribute("x").Value, CultureInfo.InvariantCulture) + trans_x).ToString(CultureInfo.InvariantCulture));
                    if (child.Attribute("y") != null)
                        child.SetAttributeValue("y", (double.Parse(child.Attribute("y").Value, CultureInfo.InvariantCulture) + trans_y).ToString(CultureInfo.InvariantCulture));
                }
            }
        }
        return group;
    }

    public void create_part_group(XElement parent_group, string part_id, XElement part, XElement label_text, double height, double width_val)
    {
        XElement part_group = new XElement(ns + "g", new XAttribute("id", this.pipe_number.ToString() + part_id));

        XElement mybbox = bbox(this.x_offset, this.y_offset, width_val, height, this.pipe_number.ToString() + part_id);
        part_group.Add(part);
        part_group.Add(label_text);
        part_group.Add(mybbox);
        
        parent_group.Add(part_group); // Toevoegen aan parent_group (anders dan Python lxml 'append' op een lokaal object)

        double xnow = this.x_offset;
        double ynow = this.y_offset;
        this.y_offset += height + this.object_spacing;

        if (this.y_offset > this.canvas_length)
        {
            this.y_offset = height + 2 * this.object_spacing;
            this.x_offset = this.max_x_offset + this.object_spacing;
            this.max_x_offset = this.x_offset + width_val;
                      
            part_group = translate(part_group, this.x_offset - xnow, -ynow + this.object_spacing);
        }
        else
        {
            if (this.x_offset + width_val > this.max_x_offset)
            {
                this.max_x_offset = this.x_offset + width_val;
            }
        }
    }

    public XElement create_foot_front(XElement parent_group, double x, double y, double mt, double w, double fh, double mh)
    {
        XElement foot_front_group = new XElement(ns +"g", new XAttribute("id", "foot_front" + this.pipe_number.ToString()));
        List<string> path_commands;

        if (!this.no_ears)
        {
            path_commands = new List<string> {
                $"M {x.ToString(CultureInfo.InvariantCulture)} {y.ToString(CultureInfo.InvariantCulture)}",
                $"h {(2 * mt + w).ToString(CultureInfo.InvariantCulture)}",
                $"v {(3 * mh + fh).ToString(CultureInfo.InvariantCulture)}",
                $"h {(-mt).ToString(CultureInfo.InvariantCulture)}",
                $"v {(-3 * mh).ToString(CultureInfo.InvariantCulture)}",
                $"h {(-w).ToString(CultureInfo.InvariantCulture)}",
                $"v {(3 * mh).ToString(CultureInfo.InvariantCulture)}",
                $"h {(-mt).ToString(CultureInfo.InvariantCulture)}",
                $"v {(-3 * mh - fh).ToString(CultureInfo.InvariantCulture)}",
                "Z"
            };
        }
        else
        {
            path_commands = new List<string> {
                $"M {x.ToString(CultureInfo.InvariantCulture)} {y.ToString(CultureInfo.InvariantCulture)}",
                $"h {(2 * mt + w).ToString(CultureInfo.InvariantCulture)}",
                $"v {fh.ToString(CultureInfo.InvariantCulture)}",
                $"h {(-(2 * mt + w)).ToString(CultureInfo.InvariantCulture)}",
                $"v {(-fh).ToString(CultureInfo.InvariantCulture)}",
                "Z"
            };
        }

        XElement foot_front_path = new XElement(ns +"path",
            new XAttribute("d", string.Join(" ", path_commands)),
            new XAttribute("style", "fill:none;stroke:red")
        );
        foot_front_group.Add(foot_front_path);
        return foot_front_group;
    }

    public XElement create_foot_front_seal(XElement parent_group, double x, double y, double mt, double w, double fh, double mh)
    {
        XElement foot_front_seal_group = new XElement(ns  +"g", new XAttribute("id", "foot_front_seal" + this.pipe_number.ToString()));
        List<string> path_commands;

        if (!this.no_ears)
        {
            path_commands = new List<string> {
                $"M {x.ToString(CultureInfo.InvariantCulture)} {y.ToString(CultureInfo.InvariantCulture)}",
                $"h {(2 * mt + w).ToString(CultureInfo.InvariantCulture)}",
                $"v {(3 * mh + fh).ToString(CultureInfo.InvariantCulture)}",
                $"h {(-mt).ToString(CultureInfo.InvariantCulture)}",
                $"v {(-(3 * mh + (fh - 3 * mt))).ToString(CultureInfo.InvariantCulture)}",
                $"h {(-w).ToString(CultureInfo.InvariantCulture)}",
                $"v {(3 * mh + (fh - 3 * mt)).ToString(CultureInfo.InvariantCulture)}",
                $"h {(-mt).ToString(CultureInfo.InvariantCulture)}",
                $"v {(-3 * mh - fh).ToString(CultureInfo.InvariantCulture)}",
                "Z"
            };
        }
        else
        {
            path_commands = new List<string> {
                $"M {x.ToString(CultureInfo.InvariantCulture)} {y.ToString(CultureInfo.InvariantCulture)}",
                $"h {(2 * mt + w).ToString(CultureInfo.InvariantCulture)}",
                $"v {fh.ToString(CultureInfo.InvariantCulture)}",
                $"h {(-mt).ToString(CultureInfo.InvariantCulture)}",
                $"v {(-(fh - 3 * mt)).ToString(CultureInfo.InvariantCulture)}",
                $"h {(-w).ToString(CultureInfo.InvariantCulture)}",
                $"v {(fh - 3 * mt).ToString(CultureInfo.InvariantCulture)}",
                $"h {(-mt).ToString(CultureInfo.InvariantCulture)}",
                $"v {(-fh).ToString(CultureInfo.InvariantCulture)}",
                "Z"
            };
        }

        XElement foot_front_seal_path = new XElement(ns +"path",
            new XAttribute("d", string.Join(" ", path_commands)),
            new XAttribute("style", "fill:none;stroke:green")
        );
        foot_front_seal_group.Add(foot_front_seal_path);
        return foot_front_seal_group;
    }

    public XElement create_tuning_handle(XElement parent_group, double x, double y, double mt)
    {
        XElement tuning_handle_group = new XElement(ns + "g",
            new XAttribute("id", "tuning_handle" + this.pipe_number.ToString()));

        List<string> path_commands = new List<string> {
        $"M {(x + 2 * mt).ToString(CultureInfo.InvariantCulture)} {y.ToString(CultureInfo.InvariantCulture)}",
        $"h {(2 * mt).ToString(CultureInfo.InvariantCulture)}",
        $"v {(10 + 3 * mt).ToString(CultureInfo.InvariantCulture)}",
        $"l {mt.ToString(CultureInfo.InvariantCulture)} {mt.ToString(CultureInfo.InvariantCulture)}",
        $"v {mt.ToString(CultureInfo.InvariantCulture)}",
        $"h {((-4) * mt).ToString(CultureInfo.InvariantCulture)}",
        $"v {(-mt).ToString(CultureInfo.InvariantCulture)}",
        $"l {mt.ToString(CultureInfo.InvariantCulture)} {((-1) * mt).ToString(CultureInfo.InvariantCulture)}",
        $"v {((-10) - mt).ToString(CultureInfo.InvariantCulture)}",
        "Z"
    };

        XElement tuning_handle = new XElement(ns + "path",
            new XAttribute("d", string.Join(" ", path_commands)),
            new XAttribute("style", "fill:none;stroke:red")
        );
        tuning_handle_group.Add(tuning_handle);
        return tuning_handle_group;
    }

    public XElement create_stopper_group(XElement parent_group, double x, double y, double width_val, double depth_val, double mt, double lt, double radius)
    {
        XElement stopper_group = new XElement(ns + "g", new XAttribute("id", "stopper_group" + this.pipe_number.ToString()));

        double outer_width = width_val - 2 * lt;
        double outer_height = depth_val - 2 * lt;
        XElement outer_rect = new XElement(ns + "rect",
            new XAttribute("x", x.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("y", y.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("width", outer_width.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("height", outer_height.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("style", "fill:none;stroke:red"),
            new XAttribute("rx", radius.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("ry", radius.ToString(CultureInfo.InvariantCulture))
        );
        stopper_group.Add(outer_rect);

        if (this.round_handle)
        {
            if (this.debug)
            {
                AppLogger.Log($"Round tuning handle active for pipe {this.pipe_number}, handle diameter = {this.handle_dia} mm");
            }
            double radius_circle = this.handle_dia / 2;
            double cx = x + outer_width / 2;
            double cy = y + outer_height / 2;
            XElement inner_circle = new XElement(ns + "circle",
                new XAttribute("cx", cx.ToString(CultureInfo.InvariantCulture)),
                new XAttribute("cy", cy.ToString(CultureInfo.InvariantCulture)),
                new XAttribute("r", radius_circle.ToString(CultureInfo.InvariantCulture)),
                new XAttribute("style", "fill:none;stroke:red")
            );
            stopper_group.Add(inner_circle);
        }
        else
        {
            double inner_width = 2 * mt;
            double inner_height = 2 * mt;
            XElement inner_rect = new XElement(ns + "rect",
                new XAttribute("x", (x + (outer_width - inner_width) / 2).ToString(CultureInfo.InvariantCulture)),
                new XAttribute("y", (y + (outer_height - inner_height) / 2).ToString(CultureInfo.InvariantCulture)),
                new XAttribute("width", inner_width.ToString(CultureInfo.InvariantCulture)),
                new XAttribute("height", inner_height.ToString(CultureInfo.InvariantCulture)),
                new XAttribute("style", "fill:none;stroke:red")
            );
            stopper_group.Add(inner_rect);
        }

        return stopper_group;
    }

    public XElement create_footblock_group(XElement parent_group, double x, double y, double width_val, double depth_val, double diameter, double delta_y)
    {
        XElement footblock_group = new XElement(ns + "g", new XAttribute("id", "footblock_group" + this.pipe_number.ToString()));
        XElement rectangle = new XElement(ns + "rect",
            new XAttribute("x", x.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("y", y.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("width", width_val.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("height", depth_val.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("style", "fill:none;stroke:red")
        );
        footblock_group.Add(rectangle);

        double circle_x = x + width_val / 2;
        double circle_y = y + delta_y + diameter / 2;
        XElement circle = new XElement(ns + "circle",
            new XAttribute("cx", circle_x.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("cy", circle_y.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("r", (diameter / 2).ToString(CultureInfo.InvariantCulture)),
            new XAttribute("style", "fill:none;stroke:red")
        );
        footblock_group.Add(circle);

        return footblock_group;
    }

    public void create_part(XElement parent_group, string breedte, string lengte, string naam, XElement shape = null)
    {
        XElement mypart = shape ?? new XElement(ns + "rect",
            new XAttribute("x", this.x_offset.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("y", this.y_offset.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("width", breedte),
            new XAttribute("height", lengte),
            new XAttribute("style", "fill:none;stroke:red")
        );

        XElement part_label_text = new XElement(ns + "text",
            new XAttribute("x", (this.x_offset + 3).ToString(CultureInfo.InvariantCulture)),
            new XAttribute("y", this.y_offset.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("font-size", "3"),
            new XAttribute("fill", "black"),
            new XAttribute("stroke", "black")
        );

        List<string> label_lines = new List<string>();
        if (naam.Length > 1)
        {
            part_label_text.SetAttributeValue("style", "font-size:3; fill: black; font-family: Arial");
            label_lines.Add(this.label);
            label_lines.Add(naam);
            label_lines.Add(((int)Math.Round(this.frequency)).ToString());
        }
        else
        {
            part_label_text.SetAttributeValue("style", "font-size:3 ; fill: black; font-family: Arial");
            label_lines.Add(naam);
        }

        foreach (var line in label_lines)
        {
            XElement tspan = new XElement(ns + "tspan",
                new XAttribute("x", (this.x_offset + float.Parse(breedte, CultureInfo.InvariantCulture) / 2).ToString(CultureInfo.InvariantCulture)),
                new XAttribute("dy", "3 "),
                new XAttribute("text-anchor", "middle"),
                new XAttribute("fill", "black"),
                new XAttribute("style", "fill: black")
            );
            tspan.Value = line;
            part_label_text.Add(tspan);
        }

        create_part_group(parent_group, naam, mypart, part_label_text, double.Parse(lengte, CultureInfo.InvariantCulture), double.Parse(breedte, CultureInfo.InvariantCulture));
    }

    public void generate_parts_table()
    {
        this.parts_table = new List<Dictionary<string, object>>();

        Action<string, double, double> add = (part, width_val, height) =>
        {
            this.parts_table.Add(new Dictionary<string, object>
            {
                { "Pipe", this.pipe_number },
                { "Label", this.label },
                { "Part", part },
                { "Width (mm)", Math.Round(width_val, 2) },
                { "Height (mm)", Math.Round(height, 2) }
            });
        };

        for (int i = 0; i < 3; i++)
            add($"fb c {i}", this.width, this.depth);
        for (int i = 0; i < 3; i++)
            add($"fb{i}", this.width, this.depth);
        
        add("fbb", this.width, this.foot_height);
        
        if (!this.no_ears)
            add("lab", this.width, 5 * this.mouth_height);
        else
            add("lab", this.width + 2 * this.wall_thickness, 5 * this.mouth_height);
            
        add("frt", this.width, this.length - 2 * this.mouth_height);
        
        for (int i = 0; i < 5; i++)
            add($"stp{i}", this.width - 2 * this.leather_thickness, this.depth - 2 * this.leather_thickness);
            
        if (!this.round_handle)
        {
            for (int i = 0; i < 2; i++)
                add($"TH {i}", this.wall_thickness * 6, 10 + this.wall_thickness * 5);
        }
        
        add("S1", this.depth + 2 * this.wall_thickness, this.length + this.foot_height);
        add("S2", this.depth + 2 * this.wall_thickness, this.length + this.foot_height);
        add("Bck", this.width, this.length + this.foot_height);
        
        if (!this.no_ears)
            add("ft_f", this.width + 2 * this.wall_thickness, this.foot_height + 3 * this.mouth_height);
        else
            add("ft_f", this.width + 2 * this.wall_thickness, this.foot_height);
            
        for (int i = 0; i < 6; i++)
            add($"rig{i}", this.width, this.depth);
            
        for (int i = 0; i < 2; i++)
            add($"rc{i}", 2 * this.wall_thickness, this.length + this.foot_height);
            
        if (!this.no_ears)
            add("ft_fs", this.width + 2 * this.wall_thickness, this.foot_height + 3 * this.mouth_height);
        else
            add("ft_fs", this.width + 2 * this.wall_thickness, this.foot_height);
    }

    public void generate_svg(double canvas_width = 210, double canvas_length = 297, string units = "mm", string file_path = "", int pipe_number = 1)
    {
        this.document_unit = units;
        this.pipe_number = pipe_number;
        
        if (this.debug)
        {
            AppLogger.Log($"in generate {canvas_width} {canvas_length} {units} {file_path} No_ears: {this.no_ears}");
            AppLogger.Log($"Bij pijp nummer { this.pipe_number}");
        }

        XElement root;
        XElement organ_pipes_layer;

        if (this.document != null)
        {
            AppLogger.Log("There is a document");
            root = this.document.Root;
            organ_pipes_layer = root.Descendants()
                        .FirstOrDefault(e => e.Name.LocalName == "g" &&
                         (string)e.Attribute("id") == "organ_pipes");

            if (organ_pipes_layer == null)
            {
                organ_pipes_layer = new XElement(ns + "g", new XAttribute("id", "organ_pipes"));
                root.Add(organ_pipes_layer);
            }
        }
        else
        {
            AppLogger.Log("There is no document");
            XNamespace ns = "http://www.w3.org/2000/svg";
            root = new XElement(ns + "svg", // Gebruik ns + "naam"
                new XAttribute("version", "1.1"),
                new XAttribute("style", "stroke-width:0.2"),
                new XAttribute("font-size", "6"),
                new XAttribute("font-family", "Arial"),
                new XAttribute("width", $"{canvas_width}{this.document_unit}"),
                new XAttribute("height", $"{canvas_length}{this.document_unit}")
            // VERWIJDER de handmatige XAttribute("xmlns", ...) regel!
            );
            root.SetAttributeValue("viewBox", $"0 0 {canvas_width.ToString(CultureInfo.InvariantCulture)} {canvas_length.ToString(CultureInfo.InvariantCulture)}");
            
            this.document = new XDocument(root);
            organ_pipes_layer = new XElement(ns + "g", new XAttribute("id", "organ_pipes"));
            root.Add(organ_pipes_layer);

            this.x_offset = this.object_spacing;
            this.y_offset = this.object_spacing;
            this.max_x_offset = 0;
        }

        if (root.Attribute("width") != null && root.Attribute("height") != null)
        {
            this.canvas_length = convert_to(this.document_unit, root.Attribute("height").Value);
        }

        AppLogger.Log("creeer pipe: " + pipe_number);
        XElement pipe_group = new XElement(ns + "g", new XAttribute("id", $"pipe{pipe_number}"));
        organ_pipes_layer.Add(pipe_group);

        // fb c
        for (int i = 0; i < 3; i++)
        {
            XElement my_shape = create_footblock_group(pipe_group,
                this.x_offset, this.y_offset,
                this.width, this.depth,
                6 * this.unit_conversion,
                2 * this.unit_conversion);

            create_part(pipe_group,
                this.width.ToString(CultureInfo.InvariantCulture),
                this.depth.ToString(CultureInfo.InvariantCulture),
                "fb c " + i,
                shape: my_shape);
        }

        // fb
        for (int i = 0; i < 3; i++)
        {
            create_part(pipe_group,
                this.width.ToString(CultureInfo.InvariantCulture),
                this.depth.ToString(CultureInfo.InvariantCulture),
                "fb" + i,
                shape: null);
        }

        // fbb
        create_part(pipe_group,
            this.width.ToString(CultureInfo.InvariantCulture),
            this.foot_height.ToString(CultureInfo.InvariantCulture),
            "fbb",
            shape: null);

        // labium
        if (!this.no_ears)
        {
            create_part(pipe_group,
                this.width.ToString(CultureInfo.InvariantCulture),
                (5 * this.mouth_height).ToString(CultureInfo.InvariantCulture),
                "lab", shape: null);
        }
        else
        {
            create_part(pipe_group,
                (this.width + this.wall_thickness * 2).ToString(CultureInfo.InvariantCulture),
                (5 * this.mouth_height).ToString(CultureInfo.InvariantCulture),
                "lab", shape: null);
        }

        // front
        create_part(pipe_group,
            this.width.ToString(CultureInfo.InvariantCulture),
            (this.length - 2 * this.mouth_height).ToString(CultureInfo.InvariantCulture),
            "frt", shape: null);

        // stopper
        for (int i = 0; i < 5; i++)
        {
            XElement my_shape = create_stopper_group(pipe_group, this.x_offset, this.y_offset,
                                                 this.width,
                                                 this.depth, this.wall_thickness, this.leather_thickness, 0);
            create_part(pipe_group,
                (this.width - 2 * this.leather_thickness).ToString(CultureInfo.InvariantCulture),
                (this.depth - 2 * this.leather_thickness).ToString(CultureInfo.InvariantCulture),
                "stp" + i,
                shape: my_shape);
        }

        // voicing handle
        if (!this.round_handle)
        {
            for (int i = 0; i < 2; i++)
            {
                XElement my_shape = create_tuning_handle(
                  pipe_group,
                  this.x_offset,
                  this.y_offset,
                  this.wall_thickness);

                create_part(pipe_group,
                    (this.wall_thickness * 6).ToString(CultureInfo.InvariantCulture),
                    (10 + this.wall_thickness * 5).ToString(CultureInfo.InvariantCulture),
                    "TH " + i,
                    shape: my_shape);
            }
        }

        // sides
        create_part(pipe_group,
            (this.depth + 2 * this.wall_thickness).ToString(CultureInfo.InvariantCulture),
            (this.length + this.foot_height).ToString(CultureInfo.InvariantCulture),
            "S1", shape: null);

        create_part(pipe_group,
            (this.depth + 2 * this.wall_thickness).ToString(CultureInfo.InvariantCulture),
            (this.length + this.foot_height).ToString(CultureInfo.InvariantCulture),
            "S2", shape: null);

        // backside
        create_part(pipe_group,
            this.width.ToString(CultureInfo.InvariantCulture),
            (this.length + this.foot_height).ToString(CultureInfo.InvariantCulture),
            "Bck", shape: null);

        // foot front
        XElement my_foot_shape = create_foot_front(pipe_group, this.x_offset, this.y_offset,
                                          this.wall_thickness,
                                          this.width, this.foot_height,
                                          this.mouth_height);

        if (!this.no_ears)
        {
            create_part(pipe_group,
                (this.width + this.wall_thickness * 2).ToString(CultureInfo.InvariantCulture),
                (this.foot_height + this.mouth_height * 3).ToString(CultureInfo.InvariantCulture),
                "ft_f",
                shape: my_foot_shape);
        }
        else
        {
            create_part(pipe_group,
                (this.width + this.wall_thickness * 2).ToString(CultureInfo.InvariantCulture),
                this.foot_height.ToString(CultureInfo.InvariantCulture),
                "ft_f",
                shape: my_foot_shape);
        }

        // rig
        for (int i = 0; i < 6; i++)
        {
            XElement my_shape = create_stopper_group(pipe_group, this.x_offset, this.y_offset,
                                                 this.width,
                                                 this.depth, this.wall_thickness, 0, 4);
            create_part(pipe_group,
                this.width.ToString(CultureInfo.InvariantCulture),
                this.depth.ToString(CultureInfo.InvariantCulture),
                "rig" + i,
                shape: my_shape);
        }

        // rig connector
        for (int i = 0; i < 2; i++)
        {
            create_part(pipe_group,
                (2 * this.wall_thickness).ToString(CultureInfo.InvariantCulture),
                (this.length + this.foot_height).ToString(CultureInfo.InvariantCulture),
                i.ToString(), shape: null);
        }

        // foot front seal
        XElement my_seal_shape = create_foot_front_seal(pipe_group, this.x_offset, this.y_offset,
                                          this.wall_thickness,
                                          this.width, this.foot_height,
                                          this.mouth_height);
        if (!this.no_ears)
        {
            create_part(pipe_group,
                (this.width + this.wall_thickness * 2).ToString(CultureInfo.InvariantCulture),
                (this.foot_height + this.mouth_height * 3).ToString(CultureInfo.InvariantCulture),
                "ft_fs",
                shape: my_seal_shape);
        }
        else
        {
            create_part(pipe_group,
                (this.width + this.wall_thickness * 2).ToString(CultureInfo.InvariantCulture),
                this.foot_height.ToString(CultureInfo.InvariantCulture),
                "ft_fs",
                shape: my_seal_shape);
        }

        // File writing logic
        if (!this.fill_canvas)
        {
            if (this.debug)
            {
                AppLogger.Log("hier wordt de file gesloten");
            }
            string file_name = Path.Combine(file_path, $"organ_pipes_{this.label.Replace(" ", "_").ToLower()}.svg");

            // Python equivalent to writing pretty print
            this.document.Save(file_name);
            
            this.document = null;
        }
    }
}
