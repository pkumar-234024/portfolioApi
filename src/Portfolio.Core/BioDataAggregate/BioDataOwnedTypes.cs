namespace Portfolio.Core.BioDataAggregate;

public class PersonalInfo
{
  public string FullName { get; set; } = string.Empty;
  public string Dob { get; set; } = string.Empty;
  public string BirthTime { get; set; } = string.Empty;
  public string BirthPlace { get; set; } = string.Empty;
  public string Height { get; set; } = string.Empty;
  public string Complexion { get; set; } = string.Empty;
  public string Religion { get; set; } = string.Empty;
  public string Caste { get; set; } = string.Empty;
  public string Gotra { get; set; } = string.Empty;
  public string ManglikStatus { get; set; } = string.Empty;
  public string MotherTongue { get; set; } = string.Empty;
  public string Diet { get; set; } = string.Empty;
  public string Habits { get; set; } = string.Empty;
}

public class CareerInfo
{
  public string Designation { get; set; } = string.Empty;
  public string CurrentOrganization { get; set; } = string.Empty;
  public string CurrentLocation { get; set; } = string.Empty;
}

public class FamilyInfo
{
  public string FatherName { get; set; } = string.Empty;
  public string FatherOccupation { get; set; } = string.Empty;
  public string MotherName { get; set; } = string.Empty;
  public string MotherOccupation { get; set; } = string.Empty;
  public List<string> Siblings { get; set; } = [];
  public string FamilyType { get; set; } = string.Empty;
  public string Values { get; set; } = string.Empty;
  public string NativePlace { get; set; } = string.Empty;
}

public class ContactInfo
{
  public string CurrentResidence { get; set; } = string.Empty;
  public string PermanentAddress { get; set; } = string.Empty;
  public string SelfPhone { get; set; } = string.Empty;
  public string FamilyPhone { get; set; } = string.Empty;
  public string Email { get; set; } = string.Empty;
}
