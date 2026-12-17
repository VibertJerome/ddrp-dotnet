import sys

from openpyxl import Workbook
from openpyxl.chart import Reference, ScatterChart, Series
from openpyxl.formatting.rule import FormulaRule
from openpyxl.styles import Alignment, Border, Font, PatternFill, Side
from openpyxl.worksheet.datavalidation import DataValidation


DEFAULT_OUTPUT_PATH = r"C:\Ctifl_SVN\DDRP\model_analyses\Frankliniella occidentalis - Model analyses.xlsx"
OUTPUT_PATH = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUTPUT_PATH

STAGE_ORDER = ["Egg", "Larva", "Prepupa", "Propupa", "Pupa"]

SOURCE_DATA = {
    "McDonald 1998": {
        "location": "Temperature-controlled assay",
        "stages": {
            "Egg": [(10, 31.3), (15, 9.2), (20, 6.7), (25, 4.1), (30, 3.1), (35, 2.5)],
            "Larva": [(10, 59), (15, 17), (20, 9.4), (25, 7.8), (30, 6.3)],
            "Propupa": [(10, 9.4), (15, 3.9), (20, 1.6), (25, 1.3), (30, 1.1)],
            "Pupa": [(10, 22.1), (15, 7.8), (20, 3.8), (25, 2.8), (30, 1.9)],
        },
    },
    "Nondillo 2008": {
        "location": "Strawberry, southern Brazil",
        "stages": {
            "Egg": [(16, 9.8), (19, 7.3), (22, 5.7), (25, 4.1), (28, 3.9), (31, 3.2)],
            "Larva": [(16, 14.4), (19, 11.2), (22, 7.4), (25, 5.5), (28, 4.7), (31, 4.5)],
            "Pupa": [(16, 8.9), (19, 6.2), (22, 5.1), (25, 3.4), (28, 3.2), (31, 2.6)],
        },
    },
    "Nielsen 2021": {
        "location": "Greenhouse strain",
        "stages": {
            "Egg": [(10, 11.2), (12, 10.1), (17, 5.15), (22, 3.55), (27, 3)],
            "Larva": [(10, 32.5), (12, 23.15), (17, 11.7), (22, 7.2), (27, 5.05)],
            "Prepupa": [(10, 6), (12, 5.2), (17, 2.1), (22, 1.45), (27, 1.05)],
            "Pupa": [(10, 13.75), (12, 11), (17, 5.8), (22, 2.6), (27, 2.35)],
        },
    },
}

NAVY = "1F4E78"
LIGHT_BLUE = "D9EAF7"
INPUT_YELLOW = "FFF2CC"
CALC_BLUE = "DDEBF7"
WARNING_ORANGE = "FCE4D6"
THIN_GREY = Side(style="thin", color="D9D9D9")
THIN_BORDER = Border(left=THIN_GREY, right=THIN_GREY, top=THIN_GREY, bottom=THIN_GREY)


def apply_header_style(ws, cells):
    for cell in cells:
        cell.font = Font(bold=True, color="FFFFFF")
        cell.fill = PatternFill("solid", fgColor=NAVY)
        cell.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
        cell.border = THIN_BORDER


def apply_input_style(cell):
    cell.fill = PatternFill("solid", fgColor=INPUT_YELLOW)
    cell.border = THIN_BORDER


def apply_calculation_style(cell):
    cell.fill = PatternFill("solid", fgColor=CALC_BLUE)
    cell.border = THIN_BORDER


def apply_table_borders(ws, start_row, end_row, start_col, end_col):
    for row in ws.iter_rows(min_row=start_row, max_row=end_row, min_col=start_col, max_col=end_col):
        for cell in row:
            cell.border = THIN_BORDER
            cell.alignment = Alignment(vertical="center")


def add_stage_chart(ws, stage, start_row, end_row, summary_row, anchor):
    chart = ScatterChart()
    chart.title = f"{stage}: temperature vs development rate"
    chart.style = 13
    chart.x_axis.title = "Temperature (deg C)"
    chart.y_axis.title = "Development rate (1/day)"
    chart.height = 7.5
    chart.width = 14

    temperatures = Reference(ws, min_col=2, min_row=start_row, max_row=end_row)
    all_rates = Reference(ws, min_col=4, min_row=start_row, max_row=end_row)
    selected_rates = Reference(ws, min_col=8, min_row=start_row, max_row=end_row)
    raw_fit = Reference(ws, min_col=9, min_row=start_row, max_row=end_row)
    forced_fit = Reference(ws, min_col=10, min_row=start_row, max_row=end_row)

    all_observed = Series(all_rates, temperatures, title="All observations")
    all_observed.graphicalProperties.line.noFill = True
    all_observed.marker.symbol = "circle"
    all_observed.marker.size = 5
    all_observed.marker.graphicalProperties.solidFill = "A6A6A6"
    observed = Series(selected_rates, temperatures, title="Selected observations")
    observed.graphicalProperties.line.noFill = True
    observed.marker.symbol = "diamond"
    observed.marker.size = 7
    raw_line = Series(raw_fit, temperatures, title="Raw regression")
    raw_line.marker.symbol = "none"
    forced_line = Series(forced_fit, temperatures, title="Forced-LDT line")
    forced_line.marker.symbol = "none"
    forced_line.graphicalProperties.line.solidFill = "C00000"

    chart.series.append(all_observed)
    chart.series.append(observed)
    chart.series.append(raw_line)
    chart.series.append(forced_line)
    ws.add_chart(chart, anchor)


def create_source_sheet(workbook, source_name, source_details):
    ws = workbook.create_sheet(source_name)
    location = source_details["location"]
    stages = source_details["stages"]

    ws["A1"] = "Source reference"
    ws["B1"] = source_name
    ws["A2"] = "Location"
    ws["B2"] = location
    ws["A3"] = "General lower development threshold (deg C)"
    ws["B3"] = "='model analyses'!$B$3"
    ws["A4"] = (
        "Set Include to 1 only for observations in the visually linear segment of the temperature-rate chart. "
        "Use 0 for excluded observations and record the rationale."
    )
    ws.merge_cells("A4:K4")
    ws["A4"].alignment = Alignment(wrap_text=True)
    ws["A4"].fill = PatternFill("solid", fgColor=WARNING_ORANGE)

    headers = [
        "Stage",
        "Temperature (deg C)",
        "Duration (days)",
        "Development rate (1/day)",
        "Include in regression (1/0)",
        "Exclusion rationale",
        "Selected temperature",
        "Selected rate",
        "Raw regression rate",
        "Forced-LDT regression rate",
        "Forced regression residual",
        None,
        "Selected temperature rank",
    ]
    for column, header in enumerate(headers, start=1):
        if header is not None:
            ws.cell(row=6, column=column, value=header)
    apply_header_style(ws, list(ws[6][:11]) + [ws["M6"]])

    validation = DataValidation(type="whole", operator="between", formula1="0", formula2="1", allow_blank=False)
    validation.error = "Enter 1 to include the point or 0 to exclude it."
    validation.errorTitle = "Invalid inclusion value"
    ws.add_data_validation(validation)

    stage_ranges = {}
    current_row = 7
    for stage in STAGE_ORDER:
        if stage not in stages:
            continue

        start_row = current_row
        for temperature, duration in stages[stage]:
            ws.cell(row=current_row, column=1, value=stage)
            ws.cell(row=current_row, column=2, value=temperature)
            ws.cell(row=current_row, column=3, value=duration)
            ws.cell(row=current_row, column=4, value=f'=IFERROR(1/C{current_row},"")')
            ws.cell(row=current_row, column=5, value=1)
            ws.cell(row=current_row, column=7, value=f'=IF(E{current_row}=1,B{current_row},"")')
            ws.cell(row=current_row, column=8, value=f'=IF(E{current_row}=1,D{current_row},"")')
            apply_input_style(ws.cell(row=current_row, column=2))
            apply_input_style(ws.cell(row=current_row, column=3))
            apply_input_style(ws.cell(row=current_row, column=5))
            apply_input_style(ws.cell(row=current_row, column=6))
            for column in [4, 7, 8, 9, 10, 11, 13]:
                apply_calculation_style(ws.cell(row=current_row, column=column))
            validation.add(ws.cell(row=current_row, column=5))
            current_row += 1

        end_row = current_row - 1
        stage_ranges[stage] = (start_row, end_row)

    final_data_row = current_row - 1
    summary_title_row = final_data_row + 3
    summary_header_row = summary_title_row + 1
    summary_table_start = summary_header_row + 1
    summary_table_end = summary_table_start + len(stage_ranges) - 1
    ws.cell(row=summary_title_row, column=1, value="Stage-level regression summary")
    ws.cell(row=summary_title_row, column=1).font = Font(bold=True, size=12)

    summary_headers = [
        "Stage",
        "Selected n",
        "Raw slope",
        "Raw intercept",
        "Intermediate LDT (deg C)",
        "Raw regression DD",
        "Forced LDT (deg C)",
        "Forced slope (zero intercept)",
        "Adjusted DD at forced LDT",
        "Raw R-squared",
        "LDT delta (raw - forced)",
        "Selected temperature range",
    ]
    for column, header in enumerate(summary_headers, start=1):
        ws.cell(row=summary_header_row, column=column, value=header)
    apply_header_style(ws, list(ws[summary_header_row][:12]))

    stage_range = f"$A$7:$A${final_data_row}"
    temperature_range = f"$B$7:$B${final_data_row}"
    rate_range = f"$D$7:$D${final_data_row}"
    include_range = f"$E$7:$E${final_data_row}"
    selected_rank_range = f"$M$7:$M${final_data_row}"

    for data_row in range(7, final_data_row + 1):
        ws.cell(
            row=data_row,
            column=13,
            value=(
                f'=IF(E{data_row}=1,COUNTIFS({stage_range},A{data_row},{include_range},1,'
                f'{temperature_range},"<="&B{data_row}),"")'
            ),
        )

    summary_row_by_stage = {}
    for index, stage in enumerate(stage_ranges):
        summary_row = summary_table_start + index
        summary_row_by_stage[stage] = summary_row
        stage_criteria = f"({stage_range}=A{summary_row})*({include_range}=1)"
        ws.cell(row=summary_row, column=1, value=stage)
        ws.cell(row=summary_row, column=2, value=f'=SUMPRODUCT({stage_criteria})')
        ws.cell(
            row=summary_row,
            column=3,
            value=(
                f'=IFERROR((B{summary_row}*SUMPRODUCT({stage_criteria}*{temperature_range}*{rate_range})'
                f'-SUMPRODUCT({stage_criteria}*{temperature_range})*SUMPRODUCT({stage_criteria}*{rate_range}))'
                f'/(B{summary_row}*SUMPRODUCT({stage_criteria}*{temperature_range}*{temperature_range})'
                f'-SUMPRODUCT({stage_criteria}*{temperature_range})^2),"")'
            ),
        )
        ws.cell(
            row=summary_row,
            column=4,
            value=(
                f'=IFERROR((SUMPRODUCT({stage_criteria}*{rate_range})'
                f'-C{summary_row}*SUMPRODUCT({stage_criteria}*{temperature_range}))/B{summary_row},"")'
            ),
        )
        ws.cell(row=summary_row, column=5, value=f'=IFERROR(-D{summary_row}/C{summary_row},"")')
        ws.cell(row=summary_row, column=6, value=f'=IFERROR(1/C{summary_row},"")')
        ws.cell(row=summary_row, column=7, value="='model analyses'!$B$3")
        ws.cell(
            row=summary_row,
            column=8,
            value=(
                f'=IFERROR(SUMPRODUCT({stage_criteria}*({temperature_range}-$B$3)*{rate_range})'
                f'/SUMPRODUCT({stage_criteria}*({temperature_range}-$B$3)*({temperature_range}-$B$3)),"")'
            ),
        )
        ws.cell(row=summary_row, column=9, value=f'=IFERROR(1/H{summary_row},"")')
        ws.cell(
            row=summary_row,
            column=10,
            value=(
                f'=IFERROR(1-SUMPRODUCT({stage_criteria}*({rate_range}-(C{summary_row}*{temperature_range}+D{summary_row}))^2)'
                f'/SUMPRODUCT({stage_criteria}*({rate_range}-SUMPRODUCT({stage_criteria}*{rate_range})/B{summary_row})^2),"")'
            ),
        )
        ws.cell(row=summary_row, column=11, value=f'=IFERROR(E{summary_row}-G{summary_row},"")')
        ws.cell(
            row=summary_row,
            column=12,
            value=(
                f'=IFERROR(SUMIFS({temperature_range},{stage_range},A{summary_row},{include_range},1,{selected_rank_range},1)&" - "'
                f'&SUMIFS({temperature_range},{stage_range},A{summary_row},{include_range},1,{selected_rank_range},B{summary_row}),"")'
            ),
        )
        apply_table_borders(ws, summary_row, summary_row, 1, 12)
        for column in range(2, 12):
            apply_calculation_style(ws.cell(row=summary_row, column=column))

    for stage, (start_row, end_row) in stage_ranges.items():
        for data_row in range(start_row, end_row + 1):
            slope_lookup = f'INDEX($C${summary_table_start}:$C${summary_table_end},MATCH(A{data_row},$A${summary_table_start}:$A${summary_table_end},0))'
            intercept_lookup = f'INDEX($D${summary_table_start}:$D${summary_table_end},MATCH(A{data_row},$A${summary_table_start}:$A${summary_table_end},0))'
            forced_slope_lookup = f'INDEX($H${summary_table_start}:$H${summary_table_end},MATCH(A{data_row},$A${summary_table_start}:$A${summary_table_end},0))'
            ws.cell(row=data_row, column=9, value=f'=IF(E{data_row}=1,{intercept_lookup}+{slope_lookup}*B{data_row},"")')
            ws.cell(row=data_row, column=10, value=f'=IF(E{data_row}=1,{forced_slope_lookup}*(B{data_row}-$B$3),"")')
            ws.cell(row=data_row, column=11, value=f'=IF(E{data_row}=1,D{data_row}-J{data_row},"")')

    apply_table_borders(ws, 7, final_data_row, 1, 11)
    ws.conditional_formatting.add(
        f"E7:E{final_data_row}",
        FormulaRule(formula=["E7=0"], fill=PatternFill("solid", fgColor=WARNING_ORANGE)),
    )

    for index, stage in enumerate(stage_ranges):
        start_row, end_row = stage_ranges[stage]
        add_stage_chart(ws, stage, start_row, end_row, summary_row_by_stage[stage], f"N{7 + index * 16}")

    ws.freeze_panes = "A7"
    ws.sheet_view.showGridLines = False
    widths = {
        "A": 15,
        "B": 18,
        "C": 16,
        "D": 21,
        "E": 23,
        "F": 30,
        "G": 20,
        "H": 16,
        "I": 20,
        "J": 27,
        "K": 24,
        "L": 27,
    }
    for column, width in widths.items():
        ws.column_dimensions[column].width = width
    for row in range(7, final_data_row + 1):
        for column in [2, 3, 4, 7, 8, 9, 10, 11, 13]:
            ws.cell(row=row, column=column).number_format = "0.0000"
    for row in summary_row_by_stage.values():
        for column in range(3, 12):
            ws.cell(row=row, column=column).number_format = "0.0000"

    audit_note_row = summary_table_end + 2
    ws.cell(
        row=audit_note_row,
        column=1,
        value=(
            "Calculation audit: raw LDT and DD use the unconstrained rate = intercept + slope x temperature regression; "
            "adjusted DD uses the zero-intercept rate = forced slope x (temperature - forced LDT) regression. "
            "Both use the same Stage and Include in regression criteria."
        ),
    )
    ws.merge_cells(start_row=audit_note_row, start_column=1, end_row=audit_note_row, end_column=12)
    ws.cell(row=audit_note_row, column=1).alignment = Alignment(wrap_text=True)
    ws.cell(row=audit_note_row, column=1).fill = PatternFill("solid", fgColor=WARNING_ORANGE)
    ws.column_dimensions["M"].hidden = True

    return summary_row_by_stage


workbook = Workbook()
workbook.calculation.calcMode = "auto"
workbook.calculation.fullCalcOnLoad = True
workbook.calculation.forceFullCalc = True

instructions = workbook.active
instructions.title = "Instructions"
instructions["A1"] = "Degree-day analysis: stage-level regression workflow"
instructions["A1"].font = Font(bold=True, size=14)
instruction_lines = [
    "1. Enter or revise raw temperature and development-duration values in the source sheets (yellow cells).",
    "2. Review the chart for each stage. Set Include to 1 only for observations in its linear temperature-rate segment; use 0 otherwise.",
    "3. Record the biological or statistical reason for each exclusion in Exclusion rationale.",
    "4. Intermediate LDT is the raw stage-specific x-intercept calculated from unshifted temperature: LDT = -intercept / slope.",
    "5. Raw regression DD is 1 / the unconstrained raw regression slope.",
    "6. Adjusted DD at forced LDT is 1 / the forced slope from a zero-intercept regression: rate = slope x (temperature - forced LDT).",
    "7. Every raw and forced result uses the same selected observations. The model analyses sheet averages only rows marked Include in average = 1.",
    "No automatic temperature cutoff is used. The prior 20 deg C rule has been removed because linearity must be selected per source and stage.",
]
for row, line in enumerate(instruction_lines, start=3):
    instructions.cell(row=row, column=1, value=line)
    instructions.cell(row=row, column=1).alignment = Alignment(wrap_text=True)
instructions.column_dimensions["A"].width = 130
instructions.sheet_view.showGridLines = False

summary = workbook.create_sheet("model analyses")
summary["A1"] = "Frankliniella occidentalis - Model analyses"
summary["A1"].font = Font(bold=True, size=14)
summary["A3"] = "General lower development threshold (deg C)"
summary["B3"] = 7.7
apply_input_style(summary["B3"])
summary["A4"] = "This is the only forced threshold. Change B3 to update all forced-LDT comparisons and adjusted stage summaries."
summary.merge_cells("A4:J4")
summary["A4"].fill = PatternFill("solid", fgColor=WARNING_ORANGE)
summary["A4"].alignment = Alignment(wrap_text=True)

comparison_headers = [
    "Source",
    "Location",
    "Stage",
    "Selected n",
    "Intermediate LDT (raw)",
    "Raw regression DD",
    "Forced LDT",
    "Adjusted DD at forced LDT",
    "LDT delta (raw - forced)",
    "Include in average (1/0)",
]
for column, header in enumerate(comparison_headers, start=1):
    summary.cell(row=7, column=column, value=header)
apply_header_style(summary, list(summary[7][:10]))

summary_rows = []
comparison_row = 8
source_summary_rows = {}
for source_name, details in SOURCE_DATA.items():
    source_summary_rows[source_name] = create_source_sheet(workbook, source_name, details)
    for stage in STAGE_ORDER:
        if stage not in source_summary_rows[source_name]:
            continue
        source_row = source_summary_rows[source_name][stage]
        source_sheet = f"'{source_name}'"
        summary.cell(row=comparison_row, column=1, value=source_name)
        summary.cell(row=comparison_row, column=2, value=details["location"])
        summary.cell(row=comparison_row, column=3, value=stage)
        summary.cell(row=comparison_row, column=4, value=f"={source_sheet}!B{source_row}")
        summary.cell(row=comparison_row, column=5, value=f"={source_sheet}!E{source_row}")
        summary.cell(row=comparison_row, column=6, value=f"={source_sheet}!F{source_row}")
        summary.cell(row=comparison_row, column=7, value=f"={source_sheet}!G{source_row}")
        summary.cell(row=comparison_row, column=8, value=f"={source_sheet}!I{source_row}")
        summary.cell(row=comparison_row, column=9, value=f"={source_sheet}!K{source_row}")
        summary.cell(row=comparison_row, column=10, value=1)
        summary_rows.append(comparison_row)
        comparison_row += 1

apply_table_borders(summary, 8, comparison_row - 1, 1, 10)
include_average_validation = DataValidation(type="whole", operator="between", formula1="0", formula2="1", allow_blank=False)
include_average_validation.error = "Enter 1 to include this reference-stage result in the final average or 0 to exclude it."
include_average_validation.errorTitle = "Invalid average inclusion value"
summary.add_data_validation(include_average_validation)
for row in summary_rows:
    for column in range(4, 10):
        apply_calculation_style(summary.cell(row=row, column=column))
        summary.cell(row=row, column=column).number_format = "0.0000"
    apply_input_style(summary.cell(row=row, column=10))
    summary.cell(row=row, column=10).number_format = "0"
    include_average_validation.add(summary.cell(row=row, column=10))
summary.conditional_formatting.add(
    f"J8:J{comparison_row - 1}",
    FormulaRule(formula=["J8=0"], fill=PatternFill("solid", fgColor="FFC7CE")),
)

final_summary_row = comparison_row + 2
summary.cell(row=final_summary_row, column=1, value="Final stage summary using the forced lower threshold")
summary.cell(row=final_summary_row, column=1).font = Font(bold=True, size=12)
final_headers = [
    "Stage",
    "Lower threshold (forced)",
    "Upper threshold (manual)",
    "Average adjusted DD",
    "References used",
    "Source locations / notes",
]
for column, header in enumerate(final_headers, start=1):
    summary.cell(row=final_summary_row + 1, column=column, value=header)
apply_header_style(summary, list(summary[final_summary_row + 1][:6]))

for index, stage in enumerate(STAGE_ORDER, start=final_summary_row + 2):
    summary.cell(row=index, column=1, value=stage)
    summary.cell(row=index, column=2, value="=$B$3")
    summary.cell(
        row=index,
        column=4,
        value=(
            f'=IFERROR(SUMPRODUCT(($C$8:$C${comparison_row - 1}=A{index})*($J$8:$J${comparison_row - 1}=1)'
            f'*$H$8:$H${comparison_row - 1})/SUMPRODUCT(($C$8:$C${comparison_row - 1}=A{index})'
            f'*($J$8:$J${comparison_row - 1}=1)),"")'
        ),
    )
    summary.cell(
        row=index,
        column=5,
        value=f'=SUMPRODUCT(($C$8:$C${comparison_row - 1}=A{index})*($J$8:$J${comparison_row - 1}=1))',
    )
    apply_input_style(summary.cell(row=index, column=3))
    for column in [2, 4, 5]:
        apply_calculation_style(summary.cell(row=index, column=column))
        summary.cell(row=index, column=column).number_format = "0.0000"

apply_table_borders(summary, final_summary_row + 2, final_summary_row + 1 + len(STAGE_ORDER), 1, 6)
summary.freeze_panes = "A8"
summary.sheet_view.showGridLines = False
summary.print_area = f"A1:J{final_summary_row + 1 + len(STAGE_ORDER)}"
summary.print_title_rows = "$1:$7"
summary.sheet_properties.pageSetUpPr.fitToPage = True
summary.page_setup.orientation = "landscape"
summary.page_setup.paperSize = summary.PAPERSIZE_A4
summary.page_setup.fitToWidth = 1
summary.page_setup.fitToHeight = 0
summary.page_margins.left = 0.25
summary.page_margins.right = 0.25
summary.page_margins.top = 0.5
summary.page_margins.bottom = 0.5
for column, width in {
    "A": 22,
    "B": 32,
    "C": 15,
    "D": 14,
    "E": 24,
    "F": 23,
    "G": 16,
    "H": 26,
    "I": 24,
    "J": 14,
}.items():
    summary.column_dimensions[column].width = width

workbook.save(OUTPUT_PATH)
print(f"Created workbook: {OUTPUT_PATH}")
