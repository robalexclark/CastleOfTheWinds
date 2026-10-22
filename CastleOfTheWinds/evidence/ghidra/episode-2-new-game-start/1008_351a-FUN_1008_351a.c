// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1008:351a; signature and types are provisional.
// Calls: [KERNEL::LOADRESOURCE, KERNEL::LOCKRESOURCE, KERNEL::FINDRESOURCE, GDI::SETMETAFILEBITS, KERNEL::GLOBALUNLOCK]
// Callers: [FUN_1098_0ba6, FUN_1008_3168]

void __cdecl16far FUN_1008_351a(void)

{
  undefined2 uVar1;
  int iVar2;
  int iVar3;
  undefined2 unaff_CS;
  undefined2 uVar4;
  undefined2 uVar5;
  
  if (DAT_10d8_4e28 == '\0') {
    iVar3 = DAT_10d8_4ef2;
    if (DAT_10d8_4ef2 == 0) {
      uVar4 = DAT_10d8_3d38;
      uVar5 = DAT_10d8_3d38;
      uVar1 = FINDRESOURCE(unaff_CS,0x105,0,1,0);
      iVar2 = LOADRESOURCE(0x32f0,uVar1);
      iVar3 = DAT_10d8_4ef2;
      if (iVar2 != 0) {
        LOCKRESOURCE(0x32f0,iVar2,uVar4,uVar5);
        DAT_10d8_4ef2 = SETMETAFILEBITS(0x32f0,iVar2);
        GLOBALUNLOCK(0x32f0,iVar2);
        iVar3 = DAT_10d8_4ef2;
      }
    }
  }
  else {
    iVar3 = DAT_10d8_4f46;
    if (DAT_10d8_4f46 == 0) {
      uVar4 = DAT_10d8_3d38;
      uVar5 = DAT_10d8_3d38;
      uVar1 = FINDRESOURCE(unaff_CS,0x105,0,2,0);
      iVar2 = LOADRESOURCE(0x32f0,uVar1);
      iVar3 = DAT_10d8_4f46;
      if (iVar2 != 0) {
        LOCKRESOURCE(0x32f0,iVar2,uVar4,uVar5);
        DAT_10d8_4f46 = SETMETAFILEBITS(0x32f0,iVar2);
        GLOBALUNLOCK(0x32f0,iVar2);
        iVar3 = DAT_10d8_4f46;
      }
    }
  }
  DAT_10d8_4dc4 = iVar3;
  return;
}


