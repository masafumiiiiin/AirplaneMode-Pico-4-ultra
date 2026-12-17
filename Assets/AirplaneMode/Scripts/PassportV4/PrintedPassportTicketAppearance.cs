using System;
using UnityEngine;
using AirplaneMode.Tickets;
namespace AirplaneMode.PassportV4
{
 // Kiosk printout is a view of the same template as the Passport album, not a second ticket design.
 public sealed class PrintedPassportTicketAppearance:MonoBehaviour
 {
  public TicketPrintController printer;
  public PassportTicketTextureFactory factory;
  public Renderer face;
  public Renderer attachedStubFace;
  public Texture mainAlphaMask;
  public Texture smallAlphaMask;
  public Vector2 faceSize=new Vector2(.18f,.07848f);
  public PassportTicketRecord CurrentRecord {get;private set;}
  public RenderTexture CurrentTexture {get;private set;}
  Material mainMaterial,smallMaterial;string signature,issuedUtc,issuedRecordId;
  void OnEnable()=>RefreshAppearance();
  void LateUpdate()=>RefreshAppearance();
  public void RefreshAppearance()
  {
   if(printer==null||factory==null||face==null||!printer.issued||printer.session?.search==null)return;
   string key=printer.recordId+"|"+printer.session.RouteId+"|"+printer.session.FocusMinutes+"|"+factory.Chinese;
   if(signature==key&&CurrentTexture!=null)return;
   var route=printer.session.search.VerifiedReference(printer.session.RouteId);if(route==null)return;
   if(issuedRecordId!=printer.recordId){issuedRecordId=printer.recordId;issuedUtc=DateTime.UtcNow.ToString("O");}
   CurrentRecord=new PassportTicketRecord{ticketId="boarding-"+printer.recordId,journeyId=printer.recordId,themeId=factory.ThemeFor(printer.session.search.Airport(route.destinationAirportId)?.country),issuedAtUtc=issuedUtc,origin=route.originAirportId,destination=route.destinationAirportId,focusSeconds=printer.session.FocusMinutes*60d,passengerName=CurrentRecord?.journeyId==printer.recordId ? CurrentRecord.passengerName : factory.PassengerName()};
   var previous=CurrentTexture;CurrentTexture=factory.Get(CurrentRecord);factory.UnpinExternal(previous);factory.PinExternal(CurrentTexture);
   if(mainMaterial==null)mainMaterial=new Material(face.sharedMaterial){name="TicketMainMaterialRuntime"};
   if(smallMaterial==null)smallMaterial=new Material(face.sharedMaterial){name="TicketSmallMaterialRuntime"};
   string destinationCity = printer.session.search.Airport(route.destinationAirportId)?.city;
   factory.BindFaces(mainMaterial, CurrentRecord, destinationCity);
   factory.BindFaces(smallMaterial, CurrentRecord, destinationCity);
   mainMaterial.SetFloat("_AtlasStart",0f);
   mainMaterial.SetFloat("_AtlasWidth",.7f);
   smallMaterial.SetFloat("_AtlasStart",.7f);
   smallMaterial.SetFloat("_AtlasWidth",.3f);
   if(mainAlphaMask!=null)mainMaterial.SetTexture("_AlphaMask",mainAlphaMask);
   if(smallAlphaMask!=null)smallMaterial.SetTexture("_AlphaMask",smallAlphaMask);
   face.sharedMaterial=mainMaterial;
   face.transform.localScale=new Vector3(faceSize.x*.7f,faceSize.y,1);
   face.transform.localPosition=new Vector3(-faceSize.x*.15f,0,0);
   face.enabled=true;
   if(attachedStubFace!=null)attachedStubFace.sharedMaterial=smallMaterial;
   signature=key;
  }
  void OnDisable(){factory?.UnpinExternal(CurrentTexture);signature=null;}
  void OnDestroy(){factory?.UnpinExternal(CurrentTexture);if(mainMaterial!=null)Destroy(mainMaterial);if(smallMaterial!=null)Destroy(smallMaterial);}
 }
}
