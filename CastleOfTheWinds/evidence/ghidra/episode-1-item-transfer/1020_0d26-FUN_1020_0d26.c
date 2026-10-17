// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1020:0d26; signature and types are provisional.
// Calls: [FUN_1020_0b5e, USER::SETCURSOR, USER::SCREENTOCLIENT, FUN_1068_0614, FUN_1020_0c2e]
// Callers: [INVENTORYWNDPROC, OBJLISTWNDPROC]

void __stdcall16far FUN_1020_0d26(undefined2 param_1,undefined2 param_2)

{
  int iVar1;
  undefined2 unaff_CS;
  undefined2 uVar2;
  undefined2 unaff_SS;
  undefined2 uVar3;
  
  uVar2 = unaff_CS;
  uVar3 = DAT_10f8_3d72;
  if (DAT_10f8_0098 == 4) {
    uVar2 = 0x2cf0;
    uVar3 = DAT_10f8_4d88;
    SCREENTOCLIENT(unaff_CS,&param_1,unaff_SS);
    iVar1 = FUN_1020_0b5e(param_1,param_2);
    if (((iVar1 == -1) && (iVar1 = FUN_1020_0c2e(param_1,param_2), iVar1 != -1)) &&
       (DAT_10f8_01c6 != iVar1)) {
      uVar2 = 0x1068;
      FUN_1068_0614(1,iVar1,*DAT_10f8_4d8c,*DAT_10f8_4dea);
    }
  }
  SETCURSOR(uVar2,uVar3);
  return;
}


