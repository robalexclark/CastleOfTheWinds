// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10f0:0000; signature and types are provisional.
// Calls: [FUN_1088_0000, FUN_1068_00f0, FUN_1068_0162, FUN_1098_12a6, FUN_1068_07c2, FUN_1068_0066, FUN_1068_00a8, FUN_1010_0c82, KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK]
// Callers: [FUN_1050_0694]

void __cdecl16far FUN_10f0_0000(void)

{
  undefined1 uVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  char in_BL;
  int unaff_BP;
  char *pcVar5;
  char *pcVar6;
  undefined2 uVar7;
  undefined2 unaff_CS;
  int local_18;
  uint local_12;
  char *local_10;
  uint local_c;
  undefined1 *local_a;
  undefined2 *local_8;
  undefined1 *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
                    /* Segment:    31
                       Offset:     00041ff0
                       Length:     08ac
                       Min Alloc:  08ac
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  _local_10 = (char *)CONCAT22(unaff_CS,(char *)&DAT_10f8_01dc);
  pcVar5 = (char *)0x211;
  pcVar6 = (char *)&DAT_10f8_0ce2;
  iVar4 = 0x600;
  do {
    for (; *pcVar5 == -1; pcVar5 = pcVar5 + 2) {
      in_BL = pcVar5[1];
    }
    *pcVar6 = *pcVar5;
    pcVar6[1] = in_BL;
    pcVar6 = pcVar6 + 3;
    pcVar5 = pcVar5 + 1;
    iVar4 = iVar4 + -1;
  } while (iVar4 != 0);
  local_18 = 0;
  do {
    uVar7 = (undefined2)((ulong)_local_10 >> 0x10);
    pcVar5 = (char *)_local_10;
    iVar4 = (*_local_10 * 0x40 + (int)pcVar5[1]) * 3;
    FUN_1010_0c82(iVar4 + 0xce2,0x10f8,pcVar5 + 2,uVar7,3);
    uVar1 = FUN_1088_0000(&local_8);
    *(undefined1 *)(iVar4 + 0xce4) = uVar1;
    FUN_1010_0c82(*local_8,0x10f8,pcVar5 + 5,uVar7,8);
    local_18 = local_18 + 1;
    _local_10 = (char *)CONCAT22(uVar7,pcVar5 + 0xd);
  } while (local_18 < 1);
  local_12 = 0;
  local_a = (undefined1 *)0x1ed;
  while( true ) {
    if (DAT_10f0_01e9 <= local_12) {
      local_6 = (undefined1 *)0x201;
      for (local_c = 0; local_c < DAT_10f0_01eb; local_c = local_c + 1) {
        FUN_1098_12a6(2,local_6[1],*local_6,local_6[3],local_6[2]);
        local_6 = local_6 + 4;
      }
      return;
    }
    uVar1 = FUN_1088_0000(&local_8);
    *(undefined1 *)(((uint)(byte)local_a[3] * 0x40 + (uint)(byte)local_a[4]) * 3 + 0xce4) = uVar1;
    if (local_8 != (undefined2 *)0x0) break;
LAB_10f0_00c6:
    local_12 = local_12 + 1;
    local_a = local_a + 5;
  }
  iVar4 = LOCALLOCK(0x10f0,local_8);
  iVar2 = FUN_1068_00a8();
  *(int *)(iVar4 + 2) = iVar2;
  if (iVar2 == 0) goto LAB_10f0_0180;
  iVar2 = FUN_1068_07c2(local_a[2],local_a[1],*local_a,1);
  if (iVar2 != 0) {
    iVar3 = FUN_1068_0162(0,0xffff,*(undefined2 *)(iVar4 + 2),iVar2);
    if (iVar3 != 0) {
      LOCALUNLOCK(0x1068,local_8);
      goto LAB_10f0_00c6;
    }
    FUN_1068_0066(iVar2);
  }
  FUN_1068_00f0(*(undefined2 *)(iVar4 + 2));
  *(undefined2 *)(iVar4 + 2) = 0;
LAB_10f0_0180:
  LOCALUNLOCK(0x1068,local_8);
  return;
}


