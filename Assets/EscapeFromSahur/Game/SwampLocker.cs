using System.Collections.Generic;
using UnityEngine;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        readonly Dictionary<Collider,Transform> looseDoors=new();
        GameObject lockerLatch,pinPad;
        Collider mainPanel;
        string lockerPin;
        bool NeedsPin=>lockerPin!=null && Done(Gear.Green) && !run.lockerUnlocked;
        bool LockerReady=>Done(Gear.Green) && !NeedsPin;
        internal string LockerObjective=>run.readCode?
            T("Код шкафа в гараже  •  ","Garage locker PIN  •  ")+lockerPin:
            T("Код в комоде у клеток • 1 этаж","PIN in dresser by cages • ground floor");

        void SpareCabinets()
        {
            MetalCabinet(new Vector3(19.31f,.055f,-12.99f),-90,1,false);
            MetalCabinet(new Vector3(LeftFence+.39f,.018f,9),90,1,false,true);
            MetalCabinet(new Vector3(5,.018f,Back-.39f),180,1,false,true);
            if(Exploring)MetalCabinet(new Vector3(19.31f,.055f,-4.05f),-90,1.92f,false);
        }

        Transform MetalCabinet(Vector3 position,float yaw,float width,bool locked,bool outdoor=false,bool inHut=false)
        {
            var root=Node("Металлический шкаф",yard,position,yaw);
            var pivot=Node("Створка",root,new Vector3(-.25f*width,0,.25f));
            foreach(var part in Read(67))
            {
                var face=part.leaf==1;
                var piece=Node("Сталь",face?pivot:root,face?-pivot.localPosition:Vector3.zero,180);
                piece.localScale=new Vector3(width,1,1);
                Visual(piece,part.mesh,part.mat);
            }
            var steel=Finish(new Color(.18f,.21f,.21f));
            if(outdoor)
                Block(root,new Vector3(0,-.01f,0),new Vector3(.46f*width,.024f,.46f),steel);
            foreach(float y in new[]{.74f,1.24f})
                Block(root,new Vector3(0,y,0),new Vector3(.49f*width,.026f,.49f),steel);
            if(!physics)return root;
            Box(root,new Vector3(0,.9f,-.235f),new Vector3(.5f*width,1.8f,.03f));
            Box(root,new Vector3(0,.36f,0),new Vector3(.5f*width,.72f,.48f));
            foreach(int side in new[]{-1,1})
                Box(root,new Vector3(side*.24f*width,.9f,0),new Vector3(.02f*width,1.8f,.49f));
            Box(pivot,new Vector3(.25f*width,.9f,0),new Vector3(.5f*width,1.8f,.045f));
            var faceBox=pivot.GetComponent<BoxCollider>();
            var body=pivot.gameObject.AddComponent<Rigidbody>();
            body.isKinematic=true;
            if(!locked)
            {
                var shelf=new Drawer{cabinet=root,inHut=inHut,outdoor=outdoor};
                RegisterTray(shelf,new Vector3(0,.78f,.09f),false);
                cabinetItems.Add(pivot,shelf);
                looseDoors.Add(faceBox,pivot);
                foreach(var c in root.GetComponents<Collider>())looseDoors[c]=pivot;
                return root;
            }
            cabinetDoor=pivot.gameObject;
            mainPanel=faceBox;
            controls[faceBox]=Gear.Green;
            lockerLatch=Tinted(66,pivot,new Vector3(.73f,.9f,.115f),colors[Gear.Green],1).gameObject;
            lockerLatch.transform.localRotation=Quaternion.identity;
            return root;
        }

        void InstallKeypad()
        {
            var panel=Node("Кодовый замок",cabinetDoor.transform,new Vector3(.47f,1.15f,.03f));
            pinPad=panel.gameObject;
            Block(panel,Vector3.zero,new Vector3(.22f,.31f,.05f),Finish(new Color(.04f,.05f,.06f)));
            var amber=Finish(new Color(1,.52f,.09f),1.2f);
            Block(panel,Vector3.up*.103f+Vector3.forward*.03f,new Vector3(.17f,.042f,.012f),amber);
            for(int i=0;i<12;i++)
                Block(panel,new Vector3((i%3-1)*.056f,.04f-i/3*.049f,.03f),new Vector3(.033f,.027f,.012f),amber);
        }
        internal bool PinAt(Collider c)=>c && c==mainPanel && NeedsPin;
        internal bool EnterLockerPin(string pin)
        {
            if(!NeedsPin || lockerPin!=pin)return false;
            run.lockerUnlocked=true;
            RefreshLocks();
            SoundStage.Play("Door.Open",mainPanel.transform.position);
            return true;
        }
        internal bool CabinetAction(Collider c,bool use,out string prompt)
        {
            prompt=null;
            if(!c || !looseDoors.TryGetValue(c,out var pivot))return false;
            bool open=Quaternion.Angle(Quaternion.identity,pivot.localRotation)>45;
            prompt=open?T("Закрыть","Close"):T("Открыть","Open");
            if(use)
            {
                pivot.localRotation=Quaternion.Euler(0,open?0:-108,0);
                if(cabinetItems.TryGetValue(pivot,out var shelf) && shelf.contents && !shelf.taken)
                    shelf.contents.gameObject.SetActive(!open);
                SoundStage.Play(open?"Closet.Close":"Closet.Open",pivot.position);
            }
            return true;
        }
    }
}
