// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:0a1a; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1010_0bb8, FUN_1050_06d2, FUN_1050_0066, FUN_1050_0162, KERNEL::LOCALUNLOCK, FUN_1040_031a, FUN_1050_07c0]
// Callers: [FUN_1070_07bc]

void __stdcall16far FUN_1070_0a1a(int param_1)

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
  int local_12;
  int local_e;
  int local_8;
  
  iVar8 = param_1 * 0xe;
  uVar1 = *(undefined2 *)(iVar8 + 0x436);
  local_12 = FUN_1010_0bb8(DAT_10d8_3d0a - *(uint *)(iVar8 + 0x42c),
                           (DAT_10d8_3d0c - *(int *)(iVar8 + 0x42e)) -
                           (uint)(DAT_10d8_3d0a < *(uint *)(iVar8 + 0x42c)),54000,0);
  if (0xf < local_12) {
    local_12 = 0xf;
  }
  if (local_12 != 0) {
    uVar10 = 0x32f0;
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
        iVar4 = FUN_1040_031a(iVar8);
        uVar2 = *(undefined2 *)(iVar4 * 5 + iVar3 + 0x2b);
        FUN_1050_06d2(0xffff,uVar1,uVar2);
        uVar10 = 0x1050;
        FUN_1050_0066(uVar2);
        iVar8 = iVar8 + -1;
        local_8 = local_8 + -1;
      } while (local_8 != 0);
    }
    LOCALUNLOCK(uVar10,uVar1);
    pbVar5 = (byte *)(param_1 * 0x16 + 0xb2);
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
        uVar6 = FUN_1040_031a(iVar3);
        iVar8 = 0;
        pbVar9 = pbVar5;
        do {
          if (uVar6 < *pbVar9) break;
          uVar6 = uVar6 - *pbVar9;
          pbVar9 = pbVar9 + 1;
          iVar8 = iVar8 + 1;
        } while (iVar8 < 0x16);
        iVar4 = FUN_1040_031a(0xf);
        piVar7 = (int *)FUN_1050_07c0(2,0,iVar8,iVar4 + 1);
        if (piVar7 == (int *)0x0) {
          return;
        }
        *(byte *)(*piVar7 + 9) = *(byte *)(*piVar7 + 9) | 1;
        iVar8 = FUN_1050_0162(0,0xffff,uVar1,piVar7);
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


