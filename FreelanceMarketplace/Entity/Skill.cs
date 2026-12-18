namespace FreelanceMarketplace.Entity;

public class Skill
{
    private int _skillId;
    private string _skillName = string.Empty;
    private int _proficiencyLevel;

    public Skill()
    {
        _skillId = 0;
        _skillName = "Not specified";
        _proficiencyLevel = 0;
    }

    public Skill(int skillId, string skillName, int proficiencyLevel = 0)
    {
        SkillId = skillId;
        SkillName = skillName;
        ProficiencyLevel = proficiencyLevel;
    }

    // Used when creating a new skill
    public Skill(string skillName)
    {
        _skillId = 0;
        SkillName = skillName;
        _proficiencyLevel = 0;
    }

    public int SkillId
    {
        get => _skillId;
        set => _skillId = value >= 0
            ? value
            : throw new ArgumentException("Skill ID cannot be negative.");
    }

    public string SkillName
    {
        get => _skillName;
        set => _skillName = !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : throw new ArgumentException("Skill name cannot be empty.");
    }

    public int ProficiencyLevel
    {
        get => _proficiencyLevel;
        set => _proficiencyLevel = (value >= 0 && value <= 5)
            ? value
            : throw new ArgumentException("Proficiency level must be between 0 and 5.");
    }
}