// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1028:07d0; signature and types are provisional.
// Calls: [FUN_1068_00a8, FUN_1088_0000, KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1020_0ed0, FUN_1040_17f8]

undefined2 __stdcall16far FUN_1028_07d0(int param_1,int param_2)

{
  byte bVar1;
  int iVar2;
  undefined2 uVar3;
  byte *pbVar4;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 local_8;
  byte local_5;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  pbVar4 = (byte *)((param_2 * 0x40 + param_1) * 3 + 0xce4);
  local_5 = *pbVar4;
  if (local_5 == 0) {
    unaff_CS = 0x1088;
    bVar1 = FUN_1088_0000(&local_8);
    *pbVar4 = bVar1;
    if (bVar1 == 0) {
      return 0;
    }
  }
  else {
    local_8 = ((undefined2 *)&DAT_10f8_4960)[local_5];
  }
  iVar2 = LOCALLOCK(unaff_CS,local_8);
  uVar3 = FUN_1068_00a8();
  *(undefined2 *)(iVar2 + 2) = uVar3;
  LOCALUNLOCK(0x1068,local_8);
  return uVar3;
}


