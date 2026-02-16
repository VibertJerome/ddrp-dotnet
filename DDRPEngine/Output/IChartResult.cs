using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ddrp_Dotnet.Engine.Output;

/// <summary>
/// Represents a chart result with display options and metadata.
/// </summary>
public interface IChartResult
{
    #region Public Properties

    /// <summary>
    /// Gets or sets a value indicating whether to display the legend.
    /// </summary>
    /// <value>
    ///   <c>true</c> to display the legend; otherwise, <c>false</c>.
    /// </value>
    bool ShowLegend { get; set; }

    /// <summary>
    /// Gets or sets the plot name.
    /// </summary>
    /// <value>
    /// The plot name.
    /// </value>
    string PlotName { get; set; }

    /// <summary>
    /// Gets or sets the title.
    /// </summary>
    /// <value>
    /// The title.
    /// </value>
    string Title { get; set; }

    #endregion Public Properties
}