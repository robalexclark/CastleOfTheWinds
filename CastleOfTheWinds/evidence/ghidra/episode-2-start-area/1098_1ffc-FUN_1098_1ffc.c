// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1098:1ffc; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, KERNEL::GLOBALUNLOCK, KERNEL::GLOBALFREE, FUN_1040_1f56, FUN_1098_23e6, FUN_1080_1c88, FUN_1098_2f8c, KERNEL::GLOBALLOCK, KERNEL::LOCALUNLOCK, FUN_1098_2f04, FUN_1010_0c82]
// Callers: [FUN_1038_07d4, FUN_1098_0ba6]

undefined2 __cdecl16far FUN_1098_1ffc(void)

{
  byte *pbVar1;
  byte bVar2;
  undefined2 *puVar3;
  int *piVar4;
  uint uVar5;
  int unaff_BP;
  int iVar6;
  byte *pbVar7;
  undefined2 uVar8;
  undefined2 uVar9;
  undefined2 *puVar10;
  int iVar11;
  undefined4 local_1a;
  int local_16;
  undefined2 local_14;
  undefined2 local_12;
  uint *local_e;
  int local_c;
  int local_a;
  byte *local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar6 = ((undefined2 *)&DAT_10d8_3d9c)[DAT_10d8_0096 * 0x12];
  if (iVar6 == 0) {
    local_14 = 0;
  }
  else {
    iVar11 = iVar6;
    puVar10 = (undefined2 *)GLOBALLOCK();
    local_1a._2_2_ = (undefined2)((ulong)puVar10 >> 0x10);
    local_1a._0_2_ = (undefined2 *)puVar10 + 2;
    local_14 = *puVar10;
    local_12 = ((undefined2 *)puVar10)[1];
    FUN_1010_0c82((undefined2 *)&DAT_10d8_4ee6,0x10d8,(uint *)local_1a,local_1a._2_2_,10,iVar11);
    puVar3 = (uint *)local_1a;
    local_1a = (uint *)CONCAT22(local_1a._2_2_,(uint *)local_1a + 5);
    DAT_10d8_425a = (int *)*local_1a;
    local_1a = (uint *)CONCAT22(local_1a._2_2_,puVar3 + 6);
    local_16 = iVar6;
    if (DAT_10d8_425a != (int *)0x0) {
      iVar6 = 0xe;
      uVar5 = puVar3[6];
      if (1 < uVar5) {
        iVar6 = uVar5 * 10 + 4;
      }
      DAT_10d8_425a = (int *)FUN_1040_1f56(iVar6,0x42);
      FUN_1010_0c82(*DAT_10d8_425a,0x10d8,(uint *)local_1a,local_1a._2_2_,iVar6,iVar11);
      ((undefined2 *)*DAT_10d8_425a)[1] = *(undefined2 *)*DAT_10d8_425a;
      local_1a = (uint *)CONCAT22(local_1a._2_2_,(uint *)((int)(uint *)local_1a + iVar6));
    }
    iVar6 = 0;
    do {
      local_a = iVar6;
      pbVar7 = (byte *)(local_a + 0xcf2);
      local_8 = (byte *)((int)(undefined2 *)&DAT_10d8_3cf2 + local_a);
      while( true ) {
        if (local_8 <= pbVar7) break;
        pbVar1 = (byte *)((int)(uint *)local_1a + 1);
        uVar5 = *local_1a;
        local_1a = (uint *)CONCAT22(local_1a._2_2_,(uint *)local_1a + 1);
        bVar2 = *pbVar1;
        local_6 = CONCAT11(bVar2,(undefined1)local_6);
        uVar5 = (uint)(byte)uVar5;
        while (uVar5 != 0) {
          *pbVar7 = bVar2;
          uVar5 = uVar5 - 1;
          pbVar7 = pbVar7 + 3;
        }
      }
      iVar6 = local_a + 1;
    } while (local_a + 1 < 3);
    uVar8 = 0x1010;
    FUN_1010_0c82((undefined2 *)&DAT_10d8_4a66,0x10d8,(uint *)local_1a,local_1a._2_2_,0x200,iVar11);
    DAT_10d8_4a66 = 0;
    local_1a._0_2_ = (uint *)CONCAT11(local_1a._1_1_ + '\x02',(undefined1)local_1a);
    local_e = (uint *)&DAT_10d8_4a68;
    do {
      if (*local_e != 0) {
        local_8 = (byte *)FUN_1040_1f56(8,0x42);
        *local_e = (uint)local_8;
        piVar4 = (int *)LOCALLOCK(0x1040,local_8);
        uVar9 = 0x1010;
        FUN_1010_0c82(piVar4,0x10d8,(uint *)local_1a,local_1a._2_2_,8);
        iVar6 = (int)(uint *)local_1a + 8;
        if (*piVar4 != 0) {
          local_a = 0x26;
          if (1 < *(byte *)((int)(uint *)local_1a + 0x1a)) {
            local_a = (uint)*(byte *)((int)(uint *)local_1a + 0x1a) * 4 + 0x22;
          }
          local_c = *piVar4;
          local_1a._0_2_ = (uint *)((int)(uint *)local_1a + 8);
          iVar6 = FUN_1040_1f56(local_a,0x42);
          *piVar4 = iVar6;
          local_6 = LOCALLOCK(0x1040,iVar6);
          FUN_1010_0c82(local_6,0x10d8,(uint *)local_1a,local_1a._2_2_,local_a);
          local_1a._0_2_ = (uint *)((int)(uint *)local_1a + local_a);
          *(int *)(local_6 + 0x1c) = iVar6;
          if (*(int *)(local_6 + 8) != 0) {
            uVar8 = FUN_1098_23e6(0,&local_1a);
            *(undefined2 *)(local_6 + 8) = uVar8;
          }
          LOCALUNLOCK(0x1010,iVar6);
          uVar9 = 0x1080;
          FUN_1080_1c88(iVar6);
          FUN_1098_2f04(iVar6,local_c);
          iVar6 = (int)(uint *)local_1a;
        }
        local_1a._0_2_ = (uint *)iVar6;
        if (piVar4[1] != 0) {
          iVar6 = FUN_1098_23e6(0,&local_1a);
          piVar4[1] = iVar6;
        }
        uVar8 = 0x32f0;
        LOCALUNLOCK(uVar9,local_8);
      }
      iVar6 = local_16;
      local_e = local_e + 1;
    } while (local_e < (uint *)&DAT_10d8_4c66);
    FUN_1098_2f8c();
    GLOBALUNLOCK(uVar8,iVar6);
    GLOBALFREE(0x32f0,iVar6);
    ((undefined2 *)&DAT_10d8_3d9c)[DAT_10d8_0096 * 0x12] = 0;
  }
  return local_14;
}


