// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1038:0af6; signature and types are provisional.
// Calls: [FUN_1088_0196, FUN_1068_06d4, FUN_1068_0066, FUN_1048_0298, FUN_1088_1a2a, KERNEL::LOCALLOCK, FUN_1068_179a, FUN_1028_04c4, FUN_10a0_1326, FUN_1048_00ca, FUN_1058_1fac, KERNEL::LOCALUNLOCK, FUN_1078_0808, FUN_1068_0162]
// Callers: [FUN_1038_04a4]

void __cdecl16far FUN_1038_0af6(void)

{
  char cVar1;
  byte bVar2;
  undefined2 *puVar3;
  char *pcVar4;
  int iVar5;
  int iVar6;
  int iVar7;
  undefined2 uVar8;
  int unaff_BP;
  int iVar9;
  undefined2 uVar10;
  undefined1 local_112 [256];
  uint local_12;
  int local_10;
  undefined2 *local_e;
  int local_c;
  undefined2 *local_a;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_10 = 0;
  iVar9 = 0;
  local_12 = (uint)*(byte *)(((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3 + 0xce4);
  if (local_12 != 0) {
    iVar9 = *(int *)(*(int *)((undefined2 *)&DAT_10f8_4960)[local_12] + 2);
  }
  if (iVar9 == 0) {
    FUN_1048_0298(0,0x1dc);
  }
  else {
    local_e = (undefined2 *)*(undefined2 *)(*DAT_10f8_4dea + 0x6c);
    uVar10 = 0x2cf0;
    local_6 = iVar9;
    iVar6 = LOCALLOCK();
    iVar5 = local_6;
    iVar7 = *(int *)(iVar6 + 0x24) + -1;
    if (-1 < iVar7) {
      local_a = (undefined2 *)(iVar7 * 5 + iVar6 + 0x2b);
      local_c = iVar6;
      local_8 = iVar7;
      do {
        puVar3 = (undefined2 *)*local_a;
        pcVar4 = (char *)*puVar3;
        if (*pcVar4 == '\x12') {
          if (*(int *)(*DAT_10f8_4dea + 0x71) == 0) {
            uVar10 = 0x1048;
            FUN_1048_0298(0,0x32f);
            goto LAB_1038_0baa;
          }
          uVar10 = 0x1068;
          iVar6 = FUN_1068_179a(*(int *)(*DAT_10f8_4dea + 0x71),puVar3);
          if (iVar6 != 0) {
            FUN_1078_0808(0,0,local_112,puVar3);
            FUN_1048_00ca(0,local_112);
            FUN_1068_06d4(0xffff,iVar5,puVar3);
            uVar10 = 0x1068;
            FUN_1068_0066(puVar3);
            goto LAB_1038_0d98;
          }
LAB_1038_0d93:
          local_10 = 1;
        }
        else if ((pcVar4[9] & 0x80U) == 0) {
LAB_1038_0baa:
          if (local_e == (undefined2 *)0x0) {
            if (local_10 == 0) {
              uVar10 = 0x1048;
              FUN_1048_0298(0,0x1db);
            }
            goto LAB_1038_0d93;
          }
          FUN_1068_06d4(0xffff,iVar5,puVar3);
          iVar6 = FUN_1068_0162(1,0xffff,local_e,puVar3);
          if (iVar6 == 0) {
            uVar8 = 0;
            goto LAB_1038_0d8d;
          }
LAB_1038_0cbe:
          FUN_1078_0808(0,0,local_112,puVar3);
          uVar10 = 0x1048;
          FUN_1048_00ca(0,local_112);
        }
        else {
          cVar1 = *pcVar4;
          bVar2 = pcVar4[1];
          if ((cVar1 != '\x0f') || (*(int *)(*DAT_10f8_4dea + 0x3f) != 0)) {
            if (((cVar1 == '\x10') && (bVar2 == 0xd)) && (*(int *)(*DAT_10f8_4dea + 0x71) == 0)) {
              FUN_1068_06d4(0xffff,iVar5,puVar3);
              iVar6 = FUN_1068_0162(1,0xe,DAT_10f8_4dea,puVar3);
              if (iVar6 != 0) goto LAB_1038_0cbe;
            }
            else {
              if (((cVar1 != '\x10') || (*(int *)(*DAT_10f8_4dea + 0x6c) != 0)) ||
                 (((bVar2 != 1 && ((bVar2 != 3 && (bVar2 != 6)))) && ((bVar2 < 10 || (0xc < bVar2)))
                  ))) goto LAB_1038_0baa;
              FUN_1068_06d4(0xffff,iVar5,puVar3);
              iVar6 = FUN_1068_0162(1,0xd,DAT_10f8_4dea,puVar3);
              if (iVar6 != 0) {
                FUN_1078_0808(0,0,local_112,puVar3);
                uVar10 = 0x1048;
                FUN_1048_00ca(0,local_112);
                local_e = puVar3;
                goto LAB_1038_0d98;
              }
            }
LAB_1038_0d56:
            uVar8 = 1;
LAB_1038_0d8d:
            uVar10 = 0x1068;
            FUN_1068_0162(uVar8,0xffff,iVar5,puVar3);
            goto LAB_1038_0d93;
          }
          FUN_1068_06d4(0xffff,iVar5,puVar3);
          iVar6 = FUN_1068_0162(1,4,DAT_10f8_4dea,puVar3);
          if (iVar6 == 0) goto LAB_1038_0d56;
          FUN_1078_0808(0,0,local_112,puVar3);
          FUN_1048_00ca(0,local_112);
          uVar10 = 0x1028;
          FUN_1028_04c4();
        }
LAB_1038_0d98:
        local_a = (undefined2 *)((int)local_a + -5);
        local_8 = local_8 + -1;
        iVar6 = local_c;
      } while (-1 < local_8);
    }
    if ((local_10 == 0) && (*(int *)(iVar6 + 6) != 0)) {
      uVar10 = 0x1058;
      FUN_1058_1fac(*(undefined2 *)(iVar6 + 6));
    }
    LOCALUNLOCK(uVar10,local_6,iVar9);
    if (local_10 == 0) {
      iVar9 = *(int *)((undefined2 *)&DAT_10f8_4960)[local_12];
      *(undefined2 *)(*(int *)((undefined2 *)&DAT_10f8_4960)[local_12] + 2) = 0;
      iVar9 = FUN_1088_1a2a(iVar9);
      if (iVar9 != 0) {
        FUN_1088_0196(local_12);
        *(undefined1 *)(((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3 + 0xce4) = 0;
      }
      FUN_1058_1fac(local_6);
    }
    FUN_10a0_1326(1,DAT_10f8_4d1d,DAT_10f8_4d1c);
  }
  return;
}


