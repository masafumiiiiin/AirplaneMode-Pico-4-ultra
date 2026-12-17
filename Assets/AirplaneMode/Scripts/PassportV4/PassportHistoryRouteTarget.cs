using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
namespace AirplaneMode.PassportV4
{
 public sealed class PassportHistoryRouteTarget:MonoBehaviour
 {
  public PassportHistoryController owner;public string journeyId;
  public void Press()=>owner.SelectJourney(journeyId);
  public void Bind(){var interactable=gameObject.AddComponent<XRSimpleInteractable>();foreach(var collider in GetComponentsInChildren<Collider>())interactable.colliders.Add(collider);interactable.selectEntered.AddListener(_=>Press());}
 }
}
