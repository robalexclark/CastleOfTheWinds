// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1008:350c; signature and types are provisional.
// Calls: [KERNEL::FINDRESOURCE, KERNEL::LOCKRESOURCE, GDI::SETMETAFILEBITS, KERNEL::GLOBALUNLOCK, KERNEL::LOADRESOURCE]
// Callers: [FUN_1008_3168, FUN_10b0_0ba6]

void __cdecl16far FUN_1008_350c(void)

{
  undefined2 uVar1;
  int iVar2;
  int iVar3;
  undefined2 unaff_CS;
  undefined2 uVar4;
  undefined2 uVar5;
  
  if (DAT_10f8_4d22 == '\0') {
    iVar3 = DAT_10f8_4dec;
    if (DAT_10f8_4dec == 0) {
      uVar4 = DAT_10f8_3d28;
      uVar5 = DAT_10f8_3d28;
      uVar1 = FINDRESOURCE(unaff_CS,0x105,0,1,0);
      iVar2 = LOADRESOURCE(0x2cf0,uVar1);
      iVar3 = DAT_10f8_4dec;
      if (iVar2 != 0) {
        LOCKRESOURCE(0x2cf0,iVar2,uVar4,uVar5);
        DAT_10f8_4dec = SETMETAFILEBITS(0x2cf0,iVar2);
        GLOBALUNLOCK(0x2cf0,iVar2);
        iVar3 = DAT_10f8_4dec;
      }
    }
  }
  else {
    iVar3 = DAT_10f8_4e46;
    if (DAT_10f8_4e46 == 0) {
      uVar4 = DAT_10f8_3d28;
      uVar5 = DAT_10f8_3d28;
      uVar1 = FINDRESOURCE(unaff_CS,0x105,0,2,0);
      iVar2 = LOADRESOURCE(0x2cf0,uVar1);
      iVar3 = DAT_10f8_4e46;
      if (iVar2 != 0) {
        LOCKRESOURCE(0x2cf0,iVar2,uVar4,uVar5);
        DAT_10f8_4e46 = SETMETAFILEBITS(0x2cf0,iVar2);
        GLOBALUNLOCK(0x2cf0,iVar2);
        iVar3 = DAT_10f8_4e46;
      }
    }
  }
  DAT_10f8_4cbe = iVar3;
  return;
}


