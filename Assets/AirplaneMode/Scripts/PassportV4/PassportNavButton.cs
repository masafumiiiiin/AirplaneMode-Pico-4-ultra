using UnityEngine;
using UnityEngine.UI;
namespace AirplaneMode.PassportV4
{
 public enum PassportAction { Navigate,Bookmark,Back,Select,Deferred }
 [RequireComponent(typeof(Button))]public sealed class PassportNavButton:MonoBehaviour
 {
  public PassportAction action;
  public PassportPage target;
  public string group;
  public int value;
  public int availablePhase=1;
  public bool initiallySelected;
  public bool toggleSelection;
  public Material defaultMaterial,selectedMaterial;
 }
}
