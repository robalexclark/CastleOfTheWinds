// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:090e; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, FUN_1058_0314, FUN_1068_0162, FUN_1068_07c2, KERNEL::LOCALLOCK, FUN_1068_06d4, FUN_1068_0066, FUN_1010_0bb8]
// Callers: [FUN_1088_0704]

void __stdcall16far FUN_1088_090e(int param_1)

{
  undefined2 uVar1;
  undefined2 uVar2;
  int iVar3;
  int iVar4;
  byte *pbVar5;
  uint uVar6;
  int *piVar7;
  int iVar8;
  byte *pbVar9;
  undefined2 uVar10;
  bool bVar11;
  int local_12;
  int local_e;
  int local_8;
  
  iVar8 = param_1 * 0xe;
  uVar1 = *(undefined2 *)(iVar8 + 0x52e);
  bVar11 = DAT_10f8_0096 == 0;
  local_12 = FUN_1010_0bb8(DAT_10f8_3cfa - *(uint *)(iVar8 + 0x524),
                           (DAT_10f8_3cfc - *(int *)(iVar8 + 0x526)) -
                           (uint)(DAT_10f8_3cfa < *(uint *)(iVar8 + 0x524)),54000,0);
  if (0xf < local_12) {
    local_12 = 0xf;
  }
  if (local_12 != 0) {
    uVar10 = 0x2cf0;
    iVar3 = LOCALLOCK(0x1010,uVar1);
    iVar8 = *(int *)(iVar3 + 0x24);
    if ((0xf < iVar8) || (local_8 = local_12, iVar8 < 0xf)) {
      local_8 = local_12 + iVar8 + -0xf;
    }
    if (local_8 < 0) {
      local_8 = 0;
    }
    if (0 < local_8) {
      do {
        iVar4 = FUN_1058_0314(iVar8);
        uVar2 = *(undefined2 *)(iVar4 * 5 + iVar3 + 0x2b);
        FUN_1068_06d4(0xffff,uVar1,uVar2);
        uVar10 = 0x1068;
        FUN_1068_0066(uVar2);
        iVar8 = iVar8 + -1;
        local_8 = local_8 + -1;
      } while (local_8 != 0);
    }
    LOCALUNLOCK(uVar10,uVar1);
    pbVar5 = (byte *)(param_1 * 0x16 + 0xa2);
    iVar3 = 0;
    iVar8 = 0x16;
    pbVar9 = pbVar5;
    do {
      iVar3 = iVar3 + (uint)*pbVar9;
      pbVar9 = pbVar9 + 1;
      iVar8 = iVar8 + -1;
    } while (iVar8 != 0);
    local_e = 0;
    if (0 < local_12) {
      do {
        uVar6 = FUN_1058_0314(iVar3);
        iVar8 = 0;
        pbVar9 = pbVar5;
        do {
          if (uVar6 < *pbVar9) break;
          uVar6 = uVar6 - *pbVar9;
          pbVar9 = pbVar9 + 1;
          iVar8 = iVar8 + 1;
        } while (iVar8 < 0x16);
        iVar4 = FUN_1058_0314((-(uint)bVar11 & 0xfffc) + 7);
        piVar7 = (int *)FUN_1068_07c2((-(param_1 == 0) & 1U) + 2,0,iVar8,iVar4 + 1);
        if (piVar7 == (int *)0x0) {
          return;
        }
        *(byte *)(*piVar7 + 9) = *(byte *)(*piVar7 + 9) | 1;
        iVar8 = FUN_1068_0162(0,0xffff,uVar1,piVar7);
        if (iVar8 == 0) {
          return;
        }
        local_e = local_e + 1;
        if (local_12 <= local_e) {
          return;
        }
      } while( true );
    }
  }
  return;
}


