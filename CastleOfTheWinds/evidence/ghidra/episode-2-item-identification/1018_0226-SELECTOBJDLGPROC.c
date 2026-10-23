// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1018:0226; signature and types are provisional.
// Calls: [USER::ENDDIALOG, USER::SENDDLGITEMMESSAGE, FUN_1018_071e, FUN_1018_02de, FUN_1048_0000, USER::MESSAGEBOX]
// Callers: []

undefined2 __stdcall16far
SELECTOBJDLGPROC(undefined2 param_1,int param_2,uint param_3,int param_4,undefined2 param_5)

{
  undefined2 uVar1;
  int iVar2;
  undefined2 uVar3;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_54 [80];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  if (param_4 == 0x110) {
    FUN_1018_02de(DAT_10d8_3d76,param_5);
LAB_1018_02cf:
    uVar1 = 1;
  }
  else {
    if (param_4 == 0x111) {
      if (param_3 == 100) {
        if (param_2 == 2) {
LAB_1018_0272:
          uVar1 = 0x32f0;
          iVar2 = SENDDLGITEMMESSAGE(unaff_CS,0,0,0,0x409,100);
          if (iVar2 == -1) {
            FUN_1048_0000(local_54,0x37b);
            unaff_CS = 0x32f0;
            iVar2 = MESSAGEBOX(0x1048,4,0xb8,0x10d8,local_54,unaff_SS);
            if (iVar2 == 6) goto LAB_1018_02c6;
          }
          else {
            uVar3 = FUN_1018_071e(DAT_10d8_3d76,iVar2,param_5);
LAB_1018_02c9:
            ENDDIALOG(uVar1,uVar3);
          }
        }
        goto LAB_1018_02cf;
      }
      if (param_3 < 0x65) {
        if ((char)param_3 == '\x01') goto LAB_1018_0272;
        if ((char)param_3 == '\x02') {
LAB_1018_02c6:
          uVar3 = 0;
          uVar1 = unaff_CS;
          goto LAB_1018_02c9;
        }
      }
    }
    uVar1 = 0;
  }
  return uVar1;
}


