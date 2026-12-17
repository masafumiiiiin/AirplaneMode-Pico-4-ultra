using UnityEngine;
namespace AirplaneMode.Flights
{
 [CreateAssetMenu(menuName="Airplane Mode/Directory UI Style",fileName="FlightDirectoryStyle")]
 public sealed class FlightDirectoryStyle:ScriptableObject
 {
  [Header("Country heading / 国家标题")]
  public float countryFontSize=19;
  public Color countryColor=new(.77f,.88f,.96f);
  public Vector2 countrySize=new(400,30);
  [Header("City rows / 城市行")]
  public Vector2 rowSize=new(400,55);
  public float columnSpacing=8;
  [Range(1,3)]public int columns=2;
  public Vector2 citySize=new(196,55);
  public Vector2 labelSize=new(184,52);
  public float cityFontSize=17;
  [Header("City state colors / 城市状态颜色")]
  public Color defaultColor=new(.24f,.38f,.53f,.9f),selectedColor=new(.18f,.63f,.92f,1);
 }
}
