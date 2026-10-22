// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10b8:0000; signature and types are provisional.
// Calls: [FUN_1050_07c0, KERNEL::LOCALLOCK, FUN_1050_0066, FUN_1050_00a8, FUN_1050_0162, FUN_1080_1d06, FUN_1070_0000, KERNEL::LOCALUNLOCK, FUN_1050_00f0, FUN_1010_0c82]
// Callers: [FUN_1038_09d0]

void __cdecl16far FUN_10b8_0000(void)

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
  uint local_18;
  uint local_12;
  char *local_10;
  uint local_c;
  char *local_a;
  undefined2 *local_8;
  char *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
                    /* Segment:    24
                       Offset:     0003fee0
                       Length:     08d3
                       Min Alloc:  08fa
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  _local_10 = (char *)CONCAT22(unaff_CS,(char *)s_Create_Character_10d8_01d9 + 3);
  pcVar5 = (char *)&DAT_10d8_0238;
  pcVar6 = (char *)&DAT_10d8_0cf2;
  iVar4 = 0x640;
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
    FUN_1010_0c82(iVar4 + 0xcf2,0x10d8,pcVar5 + 2,uVar7,3);
    uVar1 = FUN_1070_0000(&local_8);
    *(undefined1 *)(iVar4 + 0xcf4) = uVar1;
    FUN_1010_0c82(*local_8,0x10d8,pcVar5 + 5,uVar7,8);
    local_18 = local_18 + 1;
    _local_10 = (char *)CONCAT22(uVar7,pcVar5 + 0xd);
  } while (local_18 < 4);
  local_12 = 0;
  local_a = (char *)s_Undistributed_points_available__e_10d8_01ea + 0x2a;
  while( true ) {
    if (DAT_10b8_0210 <= local_12) {
      local_6 = (char *)s_Not_Enough_Memory_to_Init_Player_10d8_0217 + 0x11;
      for (local_c = 0; local_c < DAT_10b8_0212; local_c = local_c + 1) {
        FUN_1080_1d06(2,local_6[1],*local_6,local_6[3],local_6[2]);
        local_6 = local_6 + 4;
      }
      return;
    }
    uVar1 = FUN_1070_0000(&local_8);
    *(undefined1 *)(((uint)(byte)local_a[3] * 0x40 + (uint)(byte)local_a[4]) * 3 + 0xcf4) = uVar1;
    if (local_8 != (undefined2 *)0x0) break;
LAB_10b8_00c6:
    local_12 = local_12 + 1;
    local_a = local_a + 5;
  }
  iVar4 = LOCALLOCK(0x10b8,local_8);
  iVar2 = FUN_1050_00a8();
  *(int *)(iVar4 + 2) = iVar2;
  if (iVar2 == 0) goto LAB_10b8_0180;
  iVar2 = FUN_1050_07c0(local_a[2],local_a[1],*local_a,1);
  if (iVar2 != 0) {
    iVar3 = FUN_1050_0162(0,0xffff,*(undefined2 *)(iVar4 + 2),iVar2);
    if (iVar3 != 0) {
      LOCALUNLOCK(0x1050,local_8);
      goto LAB_10b8_00c6;
    }
    FUN_1050_0066(iVar2);
  }
  FUN_1050_00f0(*(undefined2 *)(iVar4 + 2));
  *(undefined2 *)(iVar4 + 2) = 0;
LAB_10b8_0180:
  LOCALUNLOCK(0x1050,local_8);
  return;
}


