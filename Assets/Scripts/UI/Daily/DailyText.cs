using ColorMelt.Meta;

namespace ColorMelt.UI
{
    /// <summary>Localized wording for daily quests, e.g. "Melt 25 blocks".</summary>
    public static class DailyText
    {
        /// <summary>Localization keys quest.&lt;Stat&gt;.one/.few/.many/.other, filled with the target.</summary>
        public static string QuestTitle(DailyQuests.Quest quest) => Localization.Plural("quest." + quest.stat, quest.target);

        public static string Progress(DailyQuests.Quest quest) => $"{quest.progress}/{quest.target}";
    }
}
