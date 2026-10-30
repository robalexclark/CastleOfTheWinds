// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:0fc4; signature and types are provisional.
// Calls: [USER::UPDATEWINDOW, USER::SETSCROLLPOS, USER::SCROLLWINDOW]
// Callers: [FUN_1020_04a4]

void __stdcall16far FUN_1028_0fc4(undefined2 param_1)

{
  int iVar1;
  int iVar2;
  uint uVar3;
  undefined2 unaff_CS;
  undefined2 uVar4;
  undefined2 uVar5;
  undefined2 uVar6;
  
  iVar2 = DAT_10d8_4cee;
  iVar1 = DAT_10d8_3d92;
  uVar5 = 0x1028;
  uVar4 = 0x1028;
  switch(param_1) {
  case 0x1f:
    if (DAT_10d8_4cee != 0) {
      DAT_10d8_4cee = DAT_10d8_4cee + -1;
    }
  case 0x20:
    uVar3 = DAT_10d8_3d92 + 1;
    DAT_10d8_3d92 =
         ((DAT_10d8_038a - DAT_10d8_4a64) - uVar3 &
         -(uint)((uint)(DAT_10d8_038a - DAT_10d8_4a64) < uVar3)) + uVar3;
    unaff_CS = uVar4;
    break;
  case 0x21:
    uVar3 = DAT_10d8_3d92 + 1;
    DAT_10d8_3d92 =
         ((DAT_10d8_038a - DAT_10d8_4a64) - uVar3 &
         -(uint)((uint)(DAT_10d8_038a - DAT_10d8_4a64) < uVar3)) + uVar3;
  case 0x22:
    uVar3 = DAT_10d8_4cee + 1;
    DAT_10d8_4cee =
         ((DAT_10d8_0388 - DAT_10d8_4e6e) - uVar3 &
         -(uint)((uint)(DAT_10d8_0388 - DAT_10d8_4e6e) < uVar3)) + uVar3;
    unaff_CS = uVar4;
    break;
  case 0x23:
    uVar3 = DAT_10d8_4cee + 1;
    DAT_10d8_4cee =
         ((DAT_10d8_0388 - DAT_10d8_4e6e) - uVar3 &
         -(uint)((uint)(DAT_10d8_0388 - DAT_10d8_4e6e) < uVar3)) + uVar3;
  case 0x24:
    unaff_CS = uVar4;
    if (DAT_10d8_3d92 != 0) {
      DAT_10d8_3d92 = DAT_10d8_3d92 + -1;
    }
    break;
  case 0x25:
    if (DAT_10d8_3d92 != 0) {
      DAT_10d8_3d92 = DAT_10d8_3d92 + -1;
    }
  case 0x1e:
    if (DAT_10d8_4cee == 0) {
      DAT_10d8_4cee = 0;
      unaff_CS = uVar5;
    }
    else {
      DAT_10d8_4cee = DAT_10d8_4cee + -1;
      unaff_CS = uVar4;
    }
    break;
  case 0x26:
    DAT_10d8_3d92 = (uint)DAT_10d8_4e23 - DAT_10d8_4a64 / 2;
    if (DAT_10d8_3d92 < 0) {
      DAT_10d8_3d92 = 0;
    }
    DAT_10d8_4cee = (uint)DAT_10d8_4e22 - DAT_10d8_4e6e / 2;
    unaff_CS = uVar5;
    if (DAT_10d8_4cee < 0) {
      DAT_10d8_4cee = 0;
    }
  }
  DAT_10d8_3d06 = DAT_10d8_4cee + DAT_10d8_4e6e;
  DAT_10d8_4ee4 = DAT_10d8_4a64 + DAT_10d8_3d92;
  uVar6 = DAT_10d8_4fc6;
  SCROLLWINDOW(unaff_CS,0,0,0,0,(iVar2 - DAT_10d8_4cee) * 0x20,(iVar1 - DAT_10d8_3d92) * 0x20);
  uVar4 = DAT_10d8_4fc6;
  SETSCROLLPOS(0x32f0,1,DAT_10d8_4cee,1);
  uVar5 = DAT_10d8_4fc6;
  SETSCROLLPOS(0x32f0,1,DAT_10d8_3d92,0);
  UPDATEWINDOW(0x32f0,DAT_10d8_4fc6,uVar5,uVar4,uVar6);
  return;
}


