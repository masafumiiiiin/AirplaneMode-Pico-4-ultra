using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
namespace AirplaneMode.PassportV4 {
 [RequireComponent(typeof(BoxCollider),typeof(Rigidbody),typeof(XRGrabInteractable))]
 public sealed class PassportTicketObject:MonoBehaviour {
  public PassportTicketAlbum owner;public string ticketId;public bool Held{get;private set;}
  bool mouseHeld;float depth;
  void Awake(){var rb=GetComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;var grab=GetComponent<XRGrabInteractable>();grab.throwOnDetach=false;grab.selectEntered.AddListener(_=>BeginHold());grab.selectExited.AddListener(_=>Release());}
  public void BeginHold(){Held=true;owner?.BeginHold(this);}
  public void Release(){Held=false;mouseHeld=false;owner?.Release(this);}
  void Update(){if(Mouse.current==null||Camera.main==null)return;var m=Mouse.current;var cam=Camera.main;if(m.leftButton.wasPressedThisFrame){var ray=cam.ScreenPointToRay(m.position.ReadValue());if(Physics.Raycast(ray,out var hit,5)&&hit.collider.gameObject==gameObject){depth=Vector3.Dot(transform.position-cam.transform.position,cam.transform.forward);mouseHeld=true;BeginHold();}}if(mouseHeld&&m.leftButton.isPressed){var ray=cam.ScreenPointToRay(m.position.ReadValue());var plane=new Plane(-cam.transform.forward,cam.transform.position+cam.transform.forward*depth);if(plane.Raycast(ray,out float distance))transform.position=ray.GetPoint(distance);}if(mouseHeld&&m.leftButton.wasReleasedThisFrame)Release();}
 }
}
