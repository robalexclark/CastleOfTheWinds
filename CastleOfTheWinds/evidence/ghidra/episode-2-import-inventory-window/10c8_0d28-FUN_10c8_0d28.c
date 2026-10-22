// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c8:0d28; signature and types are provisional.
// Calls: [USER::SCREENTOCLIENT, FUN_10c8_0b60, USER::SETCURSOR, FUN_10c8_0c30, FUN_1050_0614]
// Callers: [OBJLISTWNDPROC, INVENTORYWNDPROC]

void __stdcall16far FUN_10c8_0d28(undefined2 param_1,undefined2 param_2)

{
  int iVar1;
  undefined2 unaff_CS;
  undefined2 uVar2;
  undefined2 unaff_SS;
  undefined2 uVar3;
  
  uVar2 = unaff_CS;
  uVar3 = DAT_10d8_3d82;
  if (DAT_10d8_0098 == 4) {
    uVar2 = 0x32f0;
    uVar3 = DAT_10d8_4e8e;
    SCREENTOCLIENT(unaff_CS,&param_1,unaff_SS);
    iVar1 = FUN_10c8_0b60(param_1,param_2);
    if (((iVar1 == -1) && (iVar1 = FUN_10c8_0c30(param_1,param_2), iVar1 != -1)) &&
       (DAT_10d8_0782 != iVar1)) {
      uVar2 = 0x1050;
      FUN_1050_0614(1,iVar1,*DAT_10d8_4e92,*DAT_10d8_4ef0);
    }
  }
  SETCURSOR(uVar2,uVar3);
  return;
}


