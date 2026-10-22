// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:1212; signature and types are provisional.
// Calls: [USER::LOADCURSOR]
// Callers: [OBJLISTWNDPROC, INVENTORYWNDPROC]

int __stdcall16far FUN_1050_1212(uint param_1,undefined2 param_2)

{
  int iVar1;
  undefined1 uVar2;
  undefined2 unaff_CS;
  undefined2 uVar3;
  
  uVar2 = 1;
  uVar3 = 0x1050;
  switch(param_2) {
  case 1:
    uVar2 = 2;
    unaff_CS = uVar3;
    break;
  case 2:
    if (param_1 == 1) {
      uVar2 = 4;
      unaff_CS = uVar3;
    }
    else {
      uVar2 = 3;
      unaff_CS = uVar3;
    }
    break;
  case 3:
    uVar2 = 5;
    unaff_CS = uVar3;
    break;
  case 4:
    uVar2 = 6;
    unaff_CS = uVar3;
    break;
  case 5:
    uVar2 = 7;
    unaff_CS = uVar3;
    break;
  case 6:
    uVar2 = *(undefined1 *)(param_1 + 0x1342);
    goto LAB_1050_1292;
  case 7:
    if (param_1 < 4) {
      uVar2 = 0xc;
      unaff_CS = uVar3;
    }
    else {
      uVar2 = 0xb;
      unaff_CS = uVar3;
    }
    break;
  case 8:
    if ((param_1 < 3) || (param_1 == 4)) {
      uVar2 = 0xe;
      unaff_CS = uVar3;
    }
    else {
      uVar2 = 0xd;
      unaff_CS = uVar3;
    }
    break;
  case 9:
    if (param_1 == 1) {
      uVar2 = 0x10;
      unaff_CS = uVar3;
    }
    else if (param_1 == 8) {
      uVar2 = 0x1e;
      unaff_CS = uVar3;
    }
    else {
      uVar2 = 0xf;
      unaff_CS = uVar3;
    }
    break;
  case 10:
    uVar2 = 0x11;
    unaff_CS = uVar3;
    break;
  case 0xb:
    uVar2 = 0x12;
    unaff_CS = uVar3;
    break;
  case 0xc:
    uVar2 = 0x13;
    unaff_CS = uVar3;
    break;
  case 0xd:
    uVar2 = 0x14;
    unaff_CS = uVar3;
    break;
  case 0xe:
    uVar2 = 0x15;
    unaff_CS = uVar3;
    break;
  case 0xf:
    uVar2 = 0x16;
    unaff_CS = uVar3;
    break;
  case 0x10:
    uVar2 = *(undefined1 *)(param_1 + 0x1354);
LAB_1050_1292:
    unaff_CS = 0x1050;
    break;
  case 0x11:
    uVar2 = 0x1a;
    unaff_CS = uVar3;
    break;
  case 0x12:
    uVar2 = 0x1b;
    unaff_CS = uVar3;
    break;
  case 0x13:
    uVar2 = 0x25;
    unaff_CS = 0x1050;
    break;
  case 0x14:
    uVar2 = 0x24;
    unaff_CS = 0x1050;
  }
  iVar1 = LOADCURSOR(unaff_CS,uVar2,0);
  if (iVar1 == 0) {
    iVar1 = DAT_10d8_3d84;
  }
  return iVar1;
}


