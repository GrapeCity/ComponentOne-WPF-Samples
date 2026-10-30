using C1.WPF.Grid;
using FlexGridExplorer.Resources;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace FlexGridExplorer
{
    /// <summary>
    /// Interaction logic for ColumnLayout.xaml
    /// </summary>
    public partial class ColumnLayout : UserControl
    {
        private string FILENAME = "ColumnLayout.json";

        public ColumnLayout()
        {
            InitializeComponent();
            Tag = AppResources.ColumnLayoutDescription;

            InitializeColumnLayout();
        }

        private void OnEditColumnLayout(object sender, EventArgs e)
        {
            new ColumnLayoutForm(this.grid).ShowDialog();
        }

        private void OnSerializeColumnLayout(object sender, EventArgs e)
        {
            var serializedColumns = SerializeLayout(grid);
            File.WriteAllText(FILENAME, serializedColumns);
        }

        private void InitializeColumnLayout()
        {
            string data = null;
            if (File.Exists(FILENAME))
            {
                data = File.ReadAllText(FILENAME);
            }

            var items = Customer.GetCustomerList(100);
            grid.ItemsSource = items;
            grid.MinColumnWidth = 85;

            if (!string.IsNullOrWhiteSpace(data))
                DeserializeLayout(grid, data);
        }

        private string SerializeLayout(FlexGrid grid)
        {
            var columns = new List<ColumnInfo>();
            foreach (var col in grid.Columns)
            {
                var colInfo = new ColumnInfo { Name = col.ColumnName, IsVisible = col.IsVisible };
                columns.Add(colInfo);
            }
            return SerializeLayout(columns.ToArray());
        }

        private void DeserializeLayout(FlexGrid grid, string layout)
        {
            var columns = DeserializeLayout(layout);
            for (int i = 0; i < columns.Length; i++)
            {
                var colInfo = columns[i];
                var column = grid.Columns[colInfo.Name];
                var colIndex = grid.Columns.IndexOf(column);
                column.IsVisible = colInfo.IsVisible;
                if (colIndex != i)
                {
                    grid.Columns.Move(colIndex, i);
                }
            }
        }
        public static string SerializeLayout(ColumnInfo[] columns)
        {
            return JsonSerializer.Serialize(columns, ColumnInfoContext.Default.ColumnInfoArray);
        }

        public static ColumnInfo[] DeserializeLayout(string layout)
        {
            return JsonSerializer.Deserialize(layout, ColumnInfoContext.Default.ColumnInfoArray);
        }
    }

    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public class ColumnInfo
    {
        [JsonPropertyName("items")]
        public string Name { get; set; }

        [JsonPropertyName("isVisible")]
        public bool IsVisible { get; set; }
    }

    [JsonSerializable(typeof(ColumnInfo))]
    [JsonSerializable(typeof(ColumnInfo[]))]
    public partial class ColumnInfoContext : JsonSerializerContext
    {
    }
}
