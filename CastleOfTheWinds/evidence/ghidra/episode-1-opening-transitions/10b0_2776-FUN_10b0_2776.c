// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:2776; signature and types are provisional.
// Calls: [FUN_1010_01fa, FUN_1088_0196, FUN_1010_042e, KERNEL::OPENFILE, KERNEL::GETTEMPFILENAME, FUN_10b0_2e04, FUN_1058_1f58, FUN_10b0_191c, FUN_1010_00bc, FUN_1058_1fac, FUN_10b0_2e8c, FUN_1010_09dc, KERNEL::LOCALREALLOC, KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK, FUN_1098_1228]
// Callers: [FUN_10b0_0ba6, FUN_1050_0494]

undefined2 __cdecl16far FUN_10b0_2776(void)

{
  uint *puVar1;
  uint *puVar2;
  int iVar3;
  uint *puVar4;
  uint uVar5;
  uint uVar6;
  int *piVar7;
  int unaff_BP;
  int iVar8;
  int *piVar9;
  uint *puVar10;
  undefined2 unaff_CS;
  undefined2 uVar11;
  undefined2 unaff_SS;
  undefined1 local_1b0 [256];
  undefined1 local_b0 [136];
  uint local_28;
  uint local_26;
  undefined2 local_1a [2];
  int local_16;
  byte local_14;
  undefined1 local_13;
  int local_12;
  uint *local_10;
  uint local_e;
  uint local_c;
  int *local_a;
  int *local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  if (((undefined2 *)&DAT_10f8_3d8e)[DAT_10f8_0096 * 0x12] == 0) {
    return 0;
  }
  GETTEMPFILENAME(unaff_CS,local_1b0,unaff_SS,((undefined2 *)&DAT_10f8_3d8e)[DAT_10f8_0096 * 0x12],
                  0x84c,0x10f8);
  iVar3 = OPENFILE(0x2cf0,0,local_b0,unaff_SS,local_1b0);
  if (iVar3 == -1) {
    return 0;
  }
  local_16 = FUN_1010_042e(iVar3,0x84f);
  if (local_16 == 0) goto LAB_10b0_2b3f;
  iVar3 = FUN_1010_01fa(local_1a,4,1,local_16);
  if (((iVar3 == 1) &&
      (iVar3 = FUN_1010_01fa((undefined2 *)&DAT_10f8_4de0,10,1,local_16), iVar3 == 1)) &&
     (iVar3 = FUN_1010_01fa((undefined2 *)&DAT_10f8_4154,2,1,local_16), iVar3 == 1)) {
    if (DAT_10f8_4154 == (undefined2 *)0x0) {
LAB_10b0_28c3:
      piVar7 = (int *)0x0;
      do {
        piVar9 = piVar7 + 0x671;
        local_8 = piVar7 + 0x1e71;
        local_a = piVar7;
        while (piVar9 < local_8) {
          iVar3 = FUN_1010_01fa(&local_14,1,2,local_16);
          if (iVar3 != 2) goto LAB_10b0_2b25;
          local_6 = (uint *)CONCAT11(local_13,(undefined1)local_6);
          uVar5 = (uint)local_14;
          while (uVar5 != 0) {
            *(undefined1 *)piVar9 = local_13;
            uVar5 = uVar5 - 1;
            piVar9 = (int *)((int)piVar9 + 3);
          }
        }
        piVar7 = (int *)((int)local_a + 1);
      } while ((int)piVar7 < 3);
      iVar3 = FUN_1010_01fa((undefined2 *)&DAT_10f8_4960,2,0x100,local_16);
      if (iVar3 == 0x100) {
        DAT_10f8_4960 = 0;
        local_10 = (uint *)((int)(undefined2 *)&DAT_10f8_0000 + 1);
        local_a = (int *)&DAT_10f8_4962;
        uVar5 = local_e;
        while (*local_a == 0) {
LAB_10b0_2a96:
          local_10 = (uint *)((int)local_10 + 1);
          local_a = local_a + 1;
          if ((int *)&DAT_10f8_4b60 <= local_a) {
            FUN_10b0_2e8c();
            FUN_1010_00bc(local_16);
            FUN_1010_09dc(0x1010,local_1b0);
            ((undefined2 *)&DAT_10f8_3d8e)[DAT_10f8_0096 * 0x12] = 0;
            return local_1a[0];
          }
        }
        local_12 = FUN_1058_1f58(8,0x42);
        *local_a = local_12;
        if (local_12 != 0) {
          puVar4 = (uint *)LOCALLOCK(0x1058,local_12,8,1,local_16);
          uVar11 = 0x1010;
          iVar3 = FUN_1010_01fa(puVar4);
          if (iVar3 == 1) {
            if (*puVar4 == 0) {
LAB_10b0_2a77:
              if (puVar4[1] != 0) {
                uVar6 = FUN_10b0_191c(0,local_16);
                puVar4[1] = uVar6;
                if (uVar6 == 0) goto LAB_10b0_2ae2;
              }
              LOCALUNLOCK(uVar11,local_12);
              goto LAB_10b0_2a96;
            }
            local_c = *puVar4;
            uVar11 = 0x1058;
            uVar5 = FUN_1058_1f58(0x26,0x42);
            *puVar4 = uVar5;
            if (uVar5 == 0) goto LAB_10b0_2ae8;
            local_6 = (uint *)LOCALLOCK(0x1058,uVar5,1,0x26,local_16);
            iVar3 = FUN_1010_01fa(local_6);
            if (iVar3 == 0x26) {
              if ((byte)local_6[9] < 2) {
LAB_10b0_2a43:
                local_6[0xe] = uVar5;
                if (local_6[4] != 0) {
                  uVar6 = FUN_10b0_191c(0,local_16);
                  local_6[4] = uVar6;
                  if (uVar6 == 0) goto LAB_10b0_2adc;
                }
                LOCALUNLOCK(0x1010,uVar5);
                uVar11 = 0x1098;
                FUN_1098_1228(uVar5);
                FUN_10b0_2e04(uVar5,local_c);
                goto LAB_10b0_2a77;
              }
              local_8 = (int *)(((byte)local_6[9] - 1) * 4);
              LOCALUNLOCK(0x1010,uVar5);
              uVar6 = uVar5;
              uVar5 = LOCALREALLOC(0x2cf0,0x42,local_8 + 0x13);
              if (uVar5 != 0) {
                local_6 = (uint *)LOCALLOCK(0x2cf0,uVar5,1,local_8,local_16,uVar6);
                piVar7 = (int *)FUN_1010_01fa(local_6 + 0x13);
                if (piVar7 != local_8) goto LAB_10b0_2adc;
                goto LAB_10b0_2a43;
              }
            }
            else {
LAB_10b0_2adc:
              LOCALUNLOCK(0x1010,uVar5);
            }
LAB_10b0_2ae2:
            uVar11 = 0x1058;
            FUN_1058_1fac(uVar5);
          }
LAB_10b0_2ae8:
          LOCALUNLOCK(uVar11,local_12);
          FUN_1058_1fac(local_12);
        }
        puVar4 = local_10;
        local_10 = (uint *)0x1;
        if (1 < (int)puVar4) {
          iVar3 = 1;
          local_6 = puVar4;
          do {
            FUN_1088_0196(iVar3);
            iVar3 = iVar3 + 1;
          } while (iVar3 < (int)puVar4);
        }
        FUN_1058_1fac(DAT_10f8_4960);
        DAT_10f8_4960 = 0;
      }
    }
    else {
      iVar8 = 0xe;
      iVar3 = FUN_1010_01fa(&local_28,0xe,1,local_16);
      if (iVar3 != 1) goto LAB_10b0_2b34;
      local_26 = local_28;
      if (1 < local_28) {
        iVar8 = local_28 * 10 + 4;
      }
      DAT_10f8_4154 = (undefined2 *)FUN_1058_1f58(iVar8,0x42);
      local_6 = (uint *)*DAT_10f8_4154;
      puVar4 = &local_28;
      puVar10 = local_6;
      for (iVar3 = 7; iVar3 != 0; iVar3 = iVar3 + -1) {
        puVar2 = puVar10;
        puVar10 = puVar10 + 1;
        puVar1 = puVar4;
        puVar4 = puVar4 + 1;
        *puVar2 = *puVar1;
      }
      if ((local_28 < 2) ||
         (iVar3 = FUN_1010_01fa(local_6 + 7,10,local_28 - 1,local_16), iVar3 - local_28 == -1))
      goto LAB_10b0_28c3;
    }
LAB_10b0_2b25:
    FUN_1058_1fac(DAT_10f8_4154);
    DAT_10f8_4154 = (undefined2 *)0x0;
  }
LAB_10b0_2b34:
  FUN_1010_00bc(local_16);
LAB_10b0_2b3f:
  FUN_1010_09dc(0x1010,local_1b0);
  ((undefined2 *)&DAT_10f8_3d8e)[DAT_10f8_0096 * 0x12] = 0;
  return 0;
}


