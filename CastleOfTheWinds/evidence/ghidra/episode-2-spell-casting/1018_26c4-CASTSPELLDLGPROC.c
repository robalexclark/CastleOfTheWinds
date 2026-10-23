// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1018:26c4; signature and types are provisional.
// Calls: [USER::GETCAPTURE, USER::RELEASECAPTURE, FUN_1090_049a, USER::PEEKMESSAGE, USER::SENDDLGITEMMESSAGE, USER::SETCAPTURE, FUN_1090_0768, FUN_1000_1da2, USER::ENDDIALOG]
// Callers: []

undefined2 __stdcall16far
CASTSPELLDLGPROC(undefined2 param_1,int param_2,uint param_3,int param_4,int param_5)

{
  int iVar1;
  int iVar2;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_18 [18];
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar2 = param_5;
  if (param_4 == 0x110) {
    local_6 = 0x50;
    SENDDLGITEMMESSAGE(unaff_CS,&local_6,unaff_SS,1,0x413,0x439);
    DAT_10d8_0cd0 = 0;
    SENDDLGITEMMESSAGE(0x32f0,0,0,1,0x401,0x411);
LAB_1018_2724:
    FUN_1090_049a(param_5,iVar2);
    return 1;
  }
  if (param_4 != 0x111) {
    return 0;
  }
  if (param_3 < 0x417) {
    if (0x410 < param_3) {
      DAT_10d8_0cd0 = param_3 - 0x411;
      param_5 = DAT_10d8_0cd0;
      goto LAB_1018_2724;
    }
    if (param_3 != 1) {
      if (param_3 != 2) {
        return 0;
      }
      goto LAB_1018_27d9;
    }
  }
  else {
    if (param_3 == 0x419) {
      FUN_1000_1da2(0x10b,0,1);
      return 1;
    }
    if (param_3 != 0x439) {
      return 0;
    }
    if (param_2 != 2) {
      return 1;
    }
    SETCAPTURE();
    do {
      iVar1 = PEEKMESSAGE(0x32f0,1,0x202,0x202,0,local_18,unaff_SS);
      if (iVar1 != 0) {
        unaff_CS = 0x32f0;
        RELEASECAPTURE(0x32f0,iVar2);
        break;
      }
      iVar2 = 0x32f0;
      unaff_CS = 0x32f0;
      iVar1 = GETCAPTURE();
    } while (iVar1 == param_5);
  }
  iVar2 = SENDDLGITEMMESSAGE(unaff_CS,0,0,0,0x409,0x439);
  if (iVar2 < 0) {
    return 1;
  }
  unaff_CS = 0x1090;
  DAT_10d8_074e = FUN_1090_0768(iVar2,DAT_10d8_0cd0);
  DAT_10d8_023a = 0x29;
LAB_1018_27d9:
  ENDDIALOG(unaff_CS,0);
  return 1;
}


