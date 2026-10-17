// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10d8:0000; signature and types are provisional.
// Calls: [FUN_1068_07c2, FUN_1068_0066, KERNEL::LOCALUNLOCK, FUN_1068_0162, FUN_1068_00f0, FUN_1010_0c82, FUN_1088_0000, FUN_1068_00a8, FUN_1098_12a6, KERNEL::LOCALLOCK]
// Callers: [FUN_1050_0694]

void __cdecl16far FUN_10d8_0000(void)

{
  undefined1 uVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  char *pcVar5;
  int unaff_BP;
  undefined2 *puVar6;
  undefined1 *puVar7;
  undefined2 uVar8;
  undefined2 unaff_CS;
  int local_18;
  uint local_12;
  char *local_10;
  uint local_c;
  char *local_a;
  undefined2 *local_8;
  char *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
                    /* Segment:    28
                       Offset:     00040160
                       Length:     0c04
                       Min Alloc:  0c04
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  _local_10 = (char *)CONCAT22(unaff_CS,(char *)s_R6018___unexpected_heap_error_10f8_0be5 + 0x11);
  puVar6 = (undefined2 *)&DAT_10f8_01ce;
  puVar7 = (undefined1 *)&DAT_10f8_0ce2;
  iVar4 = 0xa00;
  do {
    *puVar7 = *(undefined1 *)puVar6;
    puVar7 = puVar7 + 3;
    puVar6 = (undefined2 *)((int)puVar6 + 1);
    iVar4 = iVar4 + -1;
  } while (iVar4 != 0);
  local_18 = 0;
  do {
    uVar8 = (undefined2)((ulong)_local_10 >> 0x10);
    pcVar5 = (char *)_local_10;
    iVar4 = (*_local_10 * 0x40 + (int)pcVar5[1]) * 3;
    FUN_1010_0c82(iVar4 + 0xce2,0x10f8,pcVar5 + 2,uVar8,3);
    uVar1 = FUN_1088_0000(&local_8);
    *(undefined1 *)(iVar4 + 0xce4) = uVar1;
    FUN_1010_0c82(*local_8,0x10f8,pcVar5 + 5,uVar8,8);
    local_18 = local_18 + 1;
    _local_10 = (char *)CONCAT22(uVar8,pcVar5 + 0xd);
  } while (local_18 == 0);
  local_12 = 0;
  local_a = (char *)s_R6009___not_enough_space_for_env_10f8_0bb7 + 0x1b;
  while( true ) {
    if (DAT_10d8_0bce <= local_12) {
      local_6 = (char *)s_R6018___unexpected_heap_error_10f8_0be5 + 1;
      for (local_c = 0; local_c < DAT_10d8_0bd0; local_c = local_c + 1) {
        FUN_1098_12a6(2,local_6[1],*local_6,local_6[3],local_6[2]);
        local_6 = local_6 + 4;
      }
      return;
    }
    uVar1 = FUN_1088_0000(&local_8);
    *(undefined1 *)(((uint)(byte)local_a[3] * 0x40 + (uint)(byte)local_a[4]) * 3 + 0xce4) = uVar1;
    if (local_8 != (undefined2 *)0x0) break;
LAB_10d8_00b8:
    local_12 = local_12 + 1;
    local_a = local_a + 5;
  }
  iVar4 = LOCALLOCK(0x10d8,local_8);
  iVar2 = FUN_1068_00a8();
  *(int *)(iVar4 + 2) = iVar2;
  if (iVar2 == 0) goto LAB_10d8_0172;
  iVar2 = FUN_1068_07c2(local_a[2],local_a[1],*local_a,1);
  if (iVar2 != 0) {
    iVar3 = FUN_1068_0162(0,0xffff,*(undefined2 *)(iVar4 + 2),iVar2);
    if (iVar3 != 0) {
      LOCALUNLOCK(0x1068,local_8);
      goto LAB_10d8_00b8;
    }
    FUN_1068_0066(iVar2);
  }
  FUN_1068_00f0(*(undefined2 *)(iVar4 + 2));
  *(undefined2 *)(iVar4 + 2) = 0;
LAB_10d8_0172:
  LOCALUNLOCK(0x1068,local_8);
  return;
}


