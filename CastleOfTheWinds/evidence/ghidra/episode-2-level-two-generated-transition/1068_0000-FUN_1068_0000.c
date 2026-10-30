// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1068:0000; signature and types are provisional.
// Calls: [KERNEL::LOCALREALLOC, FUN_1040_1f56, FUN_1010_0932]
// Callers: [FUN_1090_0e90, FUN_1078_499e, FUN_1050_1362, FUN_1038_2012, FUN_1090_13a4, FUN_1090_2ffe, FUN_1090_311a, FUN_1090_3390, FUN_1070_21e2, FUN_1070_0c64, FUN_1090_1112, FUN_1090_116a, FUN_1050_1438, FUN_1050_1538, FUN_1068_070a, FUN_1070_25a6]

undefined2 __stdcall16far
FUN_1068_0000(uint param_1,uint param_2,uint param_3,uint param_4,uint param_5,int *param_6,
             uint *param_7)

{
  uint uVar1;
  uint uVar2;
  uint uVar3;
  uint uVar4;
  uint uVar5;
  int iVar6;
  int *piVar7;
  uint *puVar8;
  int *piVar9;
  uint *puVar10;
  undefined2 unaff_CS;
  
                    /* Segment:    14
                       Offset:     00028570
                       Length:     1737
                       Min Alloc:  1738
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  if (*param_7 == 0) {
    *param_7 = param_5;
    param_7[1] = param_4;
    param_7[2] = param_3;
    param_7[3] = param_1;
    param_7[4] = param_2;
  }
  else {
    if (param_5 < *param_7) {
      uVar1 = param_7[1];
      param_7[1] = param_4;
      uVar2 = *param_7;
      *param_7 = param_5;
      uVar3 = param_7[2];
      param_7[2] = param_3;
      uVar4 = param_7[3];
      uVar5 = param_7[4];
      param_7[3] = param_1;
      param_7[4] = param_2;
      param_1 = uVar4;
      param_2 = uVar5;
      param_3 = uVar3;
      param_4 = uVar1;
      param_5 = uVar2;
    }
    if (*param_6 == 0) {
      unaff_CS = 0x1040;
      iVar6 = FUN_1040_1f56(0xe,0x42);
      *param_6 = iVar6;
      if (iVar6 == 0) {
        return 0;
      }
      piVar9 = (int *)*(undefined2 *)*param_6;
      *(undefined2 *)*(undefined2 *)*param_6 = 0;
      piVar9[1] = 1;
    }
    else {
      piVar9 = (int *)*(undefined2 *)*param_6;
    }
    if (piVar9[1] == *piVar9) {
      iVar6 = piVar9[1];
      piVar7 = (int *)LOCALREALLOC(unaff_CS,0x42,(iVar6 + 4) * 10 + 4);
      if (piVar7 == (int *)0x0) {
        return 0;
      }
      *param_6 = (int)piVar7;
      piVar9 = (int *)*piVar7;
      *(int *)(*piVar7 + 2) = iVar6 + 4;
    }
    puVar8 = (uint *)(piVar9 + *piVar9 * 5 + 2);
    param_5 = param_5 - *param_7;
    for (puVar10 = (uint *)(piVar9 + 2); (puVar10 < puVar8 && (*puVar10 < param_5));
        puVar10 = puVar10 + 5) {
      param_5 = param_5 - *puVar10;
    }
    if (puVar8 != puVar10) {
      *puVar10 = *puVar10 - param_5;
      FUN_1010_0932(puVar10 + 5,puVar10,(((int)puVar8 - (int)puVar10) / 10) * 10);
    }
    *puVar10 = param_5;
    puVar10[1] = param_4;
    puVar10[2] = param_3;
    puVar10[3] = param_1;
    puVar10[4] = param_2;
    *piVar9 = *piVar9 + 1;
  }
  return 1;
}


