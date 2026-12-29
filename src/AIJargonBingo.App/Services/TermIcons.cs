namespace AIJargonBingo_App.Services;

public static class TermIcons
{
    public static string Glyph(string id) => id switch
    {
        "q01" or "q36" or "q50" or "q56" or "q77" => "\uE7F1",
        "q02" or "q39" or "q46" or "q59" or "q83" => "\uE71B",
        "q03" or "q21" or "q26" or "q54" or "q79" => "\uE8C8",
        "q04" or "q47" or "q48" or "q57" or "q58" => "\uE8A5",
        "q05" or "q10" or "q11" or "q12" or "q13" => "\uE8BD",
        "q06" or "q22" or "q25" or "q49" or "q53" => "\uE713",
        "q07" or "q28" or "q33" or "q34" or "q80" => "\uE7BA",
        "q08" or "q41" or "q52" or "q73" or "q90" => "\uE9D2",
        "q09" or "q14" or "q17" or "q18" or "q82" => "\uE8DE",
        "q15" or "q16" or "q24" or "q27" or "q51" => "\uE70F",
        "q19" or "q20" or "q37" or "q67" or "q81" => "\uE77B",
        "q23" or "q38" or "q42" or "q45" or "q88" => "\uE8F1",
        "q29" or "q30" or "q31" or "q74" or "q76" => "\uE8A5",
        "q32" or "q43" or "q44" or "q64" or "q69" => "\uE72E",
        "q35" or "q63" or "q75" or "q78" or "q89" => "\uE73E",
        "q40" or "q55" or "q60" or "q61" or "q62" => "\uE721",
        "q65" or "q66" or "q68" or "q70" or "q71" => "\uE72E",
        "q72" or "q84" or "q85" or "q86" or "q87" => "\uE74D",
        _ => throw new InvalidDataException($"No icon for question {id}.")
    };
}
