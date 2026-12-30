using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace BigBattle
{
    public enum InputKind { KeyboardMouse=0, Keyboard2=1, Xbox=2 }

    public struct CombatInput
    {
        public Vector2 Move, AimDelta;
        public bool Fire, AltFire, Jump, Ability1, Ability2, Ultimate, Reload, Pause;
        public bool Confirm, Back, MenuLeft, MenuRight, MenuUp, MenuDown, Join, ToggleMode;
    }

    // ZERO FRONTLINE input:
    //  P1: keyboard + mouse, or an Xbox controller (toggle in hero select with Tab).
    //  P2: keyboard #2 (arrows + numpad) or an Xbox controller, joining in hero select.
    // Local same-screen, per-player input streams; gamepad / keyboard-2 aim ships with aim assist.
    public sealed class LocalInput
    {
        public InputKind Kind {get;private set;}
        public int XboxSlot {get;private set;}
        public string DeviceLabel {get;private set;}
        public bool ControllerConnected {get;private set;}
        public bool Injected;
        public CombatInput InjectedFrame;
        public float MouseSensitivity=2.6f, StickSensitivity=170f, KeyAimSpeed=150f;
        ushort previousButtons;
        Vector2 previousMenuAxis;
        float previousMoveX,previousMoveY;
        public LocalInput(InputKind kind,int xboxSlot=0){SetDevice(kind,xboxSlot);}
        public void SetDevice(InputKind kind,int xboxSlot=0)
        {
            Kind=kind;XboxSlot=xboxSlot;previousButtons=0;previousMenuAxis=Vector2.zero;previousMoveX=0;previousMoveY=0;
            DeviceLabel=kind==InputKind.Xbox?("Xbox #"+(xboxSlot+1)):kind==InputKind.Keyboard2?"键盘 2 (方向键+小键盘)":"键盘 + 鼠标";
        }
        public bool AimAssistActive=>Kind==InputKind.Xbox||Kind==InputKind.Keyboard2;
        public bool PollConnected()
        {
            if(Kind!=InputKind.Xbox)return true;
            XInput.State state;ControllerConnected=XInput.TryRead(XboxSlot,out state);return ControllerConnected;
        }
        public CombatInput Read()
        {
            if(Injected)return InjectedFrame;
            switch(Kind)
            {
                case InputKind.Xbox:return ReadXbox();
                case InputKind.Keyboard2:return ReadKeyboard2();
                default:return ReadKeyboardMouse();
            }
        }
        CombatInput ReadKeyboardMouse()
        {
            float dx=0,dy=0;
            try{dx=Input.GetAxisRaw("Mouse X")*MouseSensitivity;dy=Input.GetAxisRaw("Mouse Y")*MouseSensitivity;}catch(ArgumentException){}
            float x=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            float y=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            return new CombatInput
            {
                Move=Vector2.ClampMagnitude(new Vector2(x,y),1f),
                AimDelta=new Vector2(dx,dy),
                Fire=Input.GetMouseButton(0),
                AltFire=Input.GetMouseButton(1),
                Jump=Input.GetKeyDown(KeyCode.Space),
                Ability1=Input.GetKeyDown(KeyCode.LeftShift),
                Ability2=Input.GetKeyDown(KeyCode.E),
                Ultimate=Input.GetKeyDown(KeyCode.Q),
                Reload=Input.GetKeyDown(KeyCode.R),
                Pause=Input.GetKeyDown(KeyCode.Escape),
                Confirm=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space),
                Back=Input.GetKeyDown(KeyCode.Backspace),
                MenuLeft=Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow),
                MenuRight=Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow),
                MenuUp=Input.GetKeyDown(KeyCode.W)||Input.GetKeyDown(KeyCode.UpArrow),
                MenuDown=Input.GetKeyDown(KeyCode.S)||Input.GetKeyDown(KeyCode.DownArrow)
            };
        }
        CombatInput ReadKeyboard2()
        {
            float dt=Time.unscaledDeltaTime;
            var m=new Vector2((Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0),(Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.DownArrow)?1:0));
            float ax=((Input.GetKey(KeyCode.Keypad6)?1:0)-(Input.GetKey(KeyCode.Keypad4)?1:0))*KeyAimSpeed*dt;
            float ay=((Input.GetKey(KeyCode.Keypad8)?1:0)-(Input.GetKey(KeyCode.Keypad5)?1:0))*KeyAimSpeed*.72f*dt;
            return new CombatInput
            {
                Move=Vector2.ClampMagnitude(m,1f),
                AimDelta=new Vector2(ax,ay),
                Fire=Input.GetKey(KeyCode.Keypad0),
                AltFire=Input.GetKey(KeyCode.KeypadPeriod),
                Jump=Input.GetKeyDown(KeyCode.RightShift),
                Ability1=Input.GetKeyDown(KeyCode.Keypad1),
                Ability2=Input.GetKeyDown(KeyCode.Keypad2),
                Ultimate=Input.GetKeyDown(KeyCode.Keypad3),
                Reload=Input.GetKeyDown(KeyCode.KeypadPlus),
                Pause=Input.GetKeyDown(KeyCode.KeypadEnter),
                Confirm=Input.GetKeyDown(KeyCode.Keypad0)||Input.GetKeyDown(KeyCode.KeypadEnter),
                Back=Input.GetKeyDown(KeyCode.KeypadPeriod),
                Join=Input.GetKeyDown(KeyCode.Keypad0),
                MenuLeft=(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.Keypad4)),
                MenuRight=Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.Keypad6),
                MenuUp=Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.Keypad8),
                MenuDown=Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.Keypad5)
            };
        }
        CombatInput ReadXbox()
        {
            XInput.State state;ControllerConnected=XInput.TryRead(XboxSlot,out state);
            if(!ControllerConnected){previousButtons=0;previousMenuAxis=Vector2.zero;previousMoveX=0;previousMoveY=0;return default(CombatInput);}
            ushort buttons=state.Gamepad.Buttons;
            Func<ushort,bool> pressed=mask=>(buttons&mask)!=0&&(previousButtons&mask)==0;
            Vector2 move=Deadzone(new Vector2(state.Gamepad.ThumbLX/32767f,state.Gamepad.ThumbLY/32767f));
            Vector2 aim=Deadzone(new Vector2(state.Gamepad.ThumbRX/32767f,state.Gamepad.ThumbRY/32767f));
            float ax=Deadzone(new Vector2(move.x,0)).x, ay=Deadzone(new Vector2(0,move.y)).y;
            bool menuLeft=pressed(XInput.Left)||(ax<-.65f&&previousMoveX>=-.65f);
            bool menuRight=pressed(XInput.Right)||(ax>.65f&&previousMoveX<=.65f);
            bool menuUp=pressed(XInput.Up)||(ay>.65f&&previousMoveY<=.65f);
            bool menuDown=pressed(XInput.Down)||(ay<-.65f&&previousMoveY>=-.65f);
            previousMoveX=ax;previousMoveY=ay;
            var frame=new CombatInput
            {
                Move=move,
                AimDelta=aim*StickSensitivity*Time.unscaledDeltaTime,
                Fire=state.Gamepad.RightTrigger>128,
                AltFire=state.Gamepad.LeftTrigger>128,
                Jump=pressed(XInput.A),
                Ability1=pressed(XInput.LB),
                Ability2=pressed(XInput.RB),
                Ultimate=pressed(XInput.Y),
                Reload=pressed(XInput.X),
                Pause=pressed(XInput.Start),
                Confirm=pressed(XInput.A),
                Back=pressed(XInput.Back),
                Join=pressed(XInput.A),
                ToggleMode=pressed(XInput.B),
                MenuLeft=menuLeft,
                MenuRight=menuRight,
                MenuUp=menuUp,
                MenuDown=menuDown
            };
            previousButtons=buttons;return frame;
        }
        public static Vector2 Deadzone(Vector2 value)
        {
            float length=value.magnitude;if(length<.2f)return Vector2.zero;
            return value.normalized*Mathf.Clamp01((length-.2f)/.8f);
        }
        public void StopRumble(){if(Kind==InputKind.Xbox)XInput.Vibrate(XboxSlot,0);}
        public void Rumble(float left,float right){if(Kind!=InputKind.Xbox)return;XInput.Vibrate(XboxSlot,left,right);}
    }

    public static class XInput
    {
        public const ushort Up=0x0001,Down=0x0002,Left=0x0004,Right=0x0008,Start=0x0010,Back=0x0020,LB=0x0100,RB=0x0200,A=0x1000,B=0x2000,X=0x4000,Y=0x8000;
        [StructLayout(LayoutKind.Sequential)] public struct Pad { public ushort Buttons; public byte LeftTrigger,RightTrigger; public short ThumbLX,ThumbLY,ThumbRX,ThumbRY; }
        [StructLayout(LayoutKind.Sequential)] public struct State { public uint Packet; public Pad Gamepad; }
        [StructLayout(LayoutKind.Sequential)] struct Vibration { public ushort Left,Right; }
        static bool available=true;
        [DllImport("xinput1_4.dll",EntryPoint="XInputGetState")] static extern uint GetState(uint index,out State state);
        [DllImport("xinput1_4.dll",EntryPoint="XInputSetState")] static extern uint SetState(uint index,ref Vibration vibration);
        public static bool TryRead(int index,out State state)
        {
            state=default(State);if(!available||index<0||index>3)return false;
            try{return GetState((uint)index,out state)==0;}catch(DllNotFoundException){available=false;return false;}catch(EntryPointNotFoundException){available=false;return false;}
        }
        public static void Vibrate(int index,float amount)=>Vibrate(index,amount,amount*.6f);
        public static void Vibrate(int index,float left,float right)
        {
            if(!available||index<0||index>3)return;
            var v=new Vibration{Left=(ushort)(Mathf.Clamp01(left)*30000),Right=(ushort)(Mathf.Clamp01(right)*30000)};
            try{SetState((uint)index,ref v);}catch(DllNotFoundException){available=false;}catch(EntryPointNotFoundException){available=false;}
        }
    }

    public static class SplitScreenLayout
    {
        public const int MaxPlayers=2;
        public static Rect[] ForPlayers(int count)
        {
            if(count<1||count>MaxPlayers)throw new ArgumentOutOfRangeException(nameof(count));
            if(count==1)return new[]{new Rect(0,0,1,1)};
            return new[]{new Rect(0,0,.5f,1),new Rect(.5f,0,.5f,1)};
        }
    }

    // Pure helper used by cameras, bots, preview capture and checks.
    public static class FollowCameraMath
    {
        public static Vector3 FlatForward(float yaw)=>new Vector3(Mathf.Sin(yaw*Mathf.Deg2Rad),0,Mathf.Cos(yaw*Mathf.Deg2Rad));
        public static Vector3 FlatRight(float yaw)=>new Vector3(Mathf.Cos(yaw*Mathf.Deg2Rad),0,-Mathf.Sin(yaw*Mathf.Deg2Rad));
        // Pure managed math (no Quaternion native call) so offline source checks can exercise it.
        public static Vector3 LookDirection(float yaw,float pitch)
        {
            float yr=yaw*Mathf.Deg2Rad,pr=pitch*Mathf.Deg2Rad;float cp=Mathf.Cos(pr);
            return new Vector3(Mathf.Sin(yr)*cp,-Mathf.Sin(pr),Mathf.Cos(yr)*cp);
        }
        public static Vector2 MoveToWorld(Vector2 move,float yaw)
        {
            Vector3 f=FlatForward(yaw),r=FlatRight(yaw);Vector3 d=f*move.y+r*move.x;return new Vector2(d.x,d.z);
        }
        public static Vector3 MoveToWorld3(Vector2 move,float yaw)
        {
            Vector3 f=FlatForward(yaw),r=FlatRight(yaw);return f*move.y+r*move.x;
        }
        public static float AngleDelta(float fromYaw,float toYaw){return Mathf.Repeat(toYaw-fromYaw+180f,360f)-180f;}
        public static float AngleDeltaDeg(float from,float to)=>Mathf.Repeat(to-from+180f,360f)-180f;
        public static float ApproachAngle(float current,float target,float maxStep) => current+Mathf.Clamp(AngleDeltaDeg(current,target),-maxStep,maxStep);
    }
}
