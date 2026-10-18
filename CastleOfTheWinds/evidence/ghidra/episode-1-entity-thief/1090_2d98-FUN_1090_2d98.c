// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:2d98; signature and types are provisional.
// Calls: [FUN_1010_0bb8, FUN_1068_179a, FUN_1068_18c4, FUN_1068_0066, FUN_1058_0314, FUN_1048_0298, FUN_1068_06d4, FUN_1028_04c4, FUN_1028_09dc]
// Callers: [FUN_1090_1140]

int * __stdcall16far FUN_1090_2d98(int param_1)

{
  undefined2 uVar1;
  int iVar2;
  char *pcVar3;
  bool bVar4;
  int iVar5;
  uint uVar6;
  undefined2 uVar7;
  char *pcVar8;
  int iVar9;
  char *pcVar10;
  int *piVar11;
  undefined4 uVar12;
  int iVar13;
  int *piVar14;
  int *local_10;
  int local_e;

  piVar11 = (int *)0x0;
  iVar5 = FUN_1058_0314(2);
  if (iVar5 == 0) {
    local_10 = (int *)0x0;
    piVar14 = (int *)*(undefined2 *)(*DAT_10f8_4dea + 0x3f);
    if (piVar14 != (int *)0x0) {
      pcVar3 = (char *)*piVar14;
      if (*pcVar3 == '\x0f') {
        pcVar8 = pcVar3 + *(int *)(pcVar3 + 0x24) * 5 + 0x28;
        pcVar10 = pcVar3 + 0x28;
        if (pcVar10 < pcVar8) {
          iVar5 = 0;
          do {
            if (*(int *)(pcVar10 + 3) != 0) {
              iVar5 = iVar5 + 1;
            }
            pcVar10 = pcVar10 + 5;
          } while (pcVar10 < pcVar8);
        }
        else {
          iVar5 = 0;
        }
        piVar11 = local_10;
        if (iVar5 != 0) {
          iVar5 = FUN_1058_0314(iVar5);
          pcVar10 = pcVar3 + 0x28;
          if (pcVar10 < pcVar8) {
            iVar9 = -1;
            do {
              if ((*(int *)(pcVar10 + 3) != 0) && (iVar9 = iVar9 + 1, iVar9 == iVar5)) {
                piVar11 = *(int **)(pcVar10 + 3);
                iVar5 = (int)(pcVar10 + (-0x28 - (int)pcVar3)) / 5;
                goto LAB_1090_2f70;
              }
              pcVar10 = pcVar10 + 5;
            } while (pcVar10 < pcVar8);
          }
        }
      }
      else {
        iVar5 = 4;
        piVar11 = piVar14;
        piVar14 = DAT_10f8_4dea;
LAB_1090_2f70:
        FUN_1068_06d4(iVar5,piVar14,piVar11);
      }
      if (piVar11 != (int *)0x0) {
        FUN_1048_0298(1,0x2d3);
        FUN_1028_04c4();
        if ((*(byte *)(*piVar11 + 9) & 0x80) != 0) {
          FUN_1028_09dc(piVar11);
        }
      }
    }
  }
  else {
    piVar14 = (int *)*(int *)(*DAT_10f8_4dea + 0x71);
    if (piVar14 == (int *)0x0) goto LAB_1090_2fa2;
    uVar6 = FUN_1058_0314(100);
    if (((uint)(int)DAT_10f8_4cef >> 2) + DAT_10f8_4d04 + 0x1e < uVar6) {
      bVar4 = false;
      uVar1 = *(undefined2 *)(*(int *)*(undefined2 *)(param_1 + 8) + 0x2b);
      iVar5 = 1;
      local_e = 5;
      do {
        iVar9 = *(int *)*(undefined2 *)(local_e + *piVar14 + 0x26);
        iVar2 = *(int *)(iVar9 + 0x12);
        iVar9 = *(int *)(iVar9 + 0x14);
        if (iVar9 != 0 || iVar2 != 0) {
          bVar4 = true;
          iVar13 = iVar5;
          piVar11 = piVar14;
          uVar12 = FUN_1010_0bb8(iVar2,iVar9,10,0);
          uVar6 = (uint)uVar12;
          if (((int)((ulong)uVar12 >> 0x10) != 0) || (200 < uVar6)) {
            uVar6 = 200;
          }
          if (uVar6 == 0) {
            uVar6 = 1;
          }
          uVar7 = FUN_1068_18c4(uVar6,0,iVar13,piVar11);
          iVar9 = FUN_1068_179a(uVar1,uVar7);
          if (iVar9 == 0) {
            FUN_1068_179a(piVar14,uVar7);
          }
          FUN_1068_0066(uVar7);
        }
        iVar5 = iVar5 + 1;
        local_e = local_e + 5;
      } while (local_e < 0x15);
      if (!bVar4) goto LAB_1090_2fa2;
      FUN_1048_0298(1,0x2d2);
      piVar11 = (int *)((int)(undefined2 *)&DAT_10f8_0000 + 1);
    }
  }
  if (piVar11 != (int *)0x0) {
    return piVar11;
  }
LAB_1090_2fa2:
  FUN_1048_0298(1,0x2d4);
  return (int *)0x0;
}
