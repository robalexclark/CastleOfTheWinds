// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1068:03e0; signature and types are provisional.
// Calls: [KERNEL::LOCALREALLOC, FUN_1010_0932, FUN_1040_1f56]
// Callers: [FUN_1070_0c64, FUN_1078_440c]

undefined2 __stdcall16far
FUN_1068_03e0(uint param_1,uint param_2,uint param_3,uint param_4,uint param_5,int *param_6)

{
  int iVar1;
  undefined2 *puVar2;
  undefined2 uVar3;
  int *piVar4;
  int *piVar5;
  uint *puVar6;
  uint *puVar7;
  undefined2 unaff_CS;
  
  if (*param_6 == 0) {
    unaff_CS = 0x1040;
    puVar2 = (undefined2 *)FUN_1040_1f56(0xe,0x42);
    *param_6 = (int)puVar2;
    if (puVar2 != (undefined2 *)0x0) {
      piVar5 = (int *)*puVar2;
      *(undefined2 *)*puVar2 = 0;
      piVar5[1] = 1;
      goto LAB_1068_0428;
    }
LAB_1068_040a:
    uVar3 = 0;
  }
  else {
    piVar5 = (int *)*(undefined2 *)*param_6;
LAB_1068_0428:
    if (piVar5[1] == *piVar5) {
      iVar1 = piVar5[1];
      piVar4 = (int *)LOCALREALLOC(unaff_CS,0x42,(iVar1 + 4) * 10 + 4);
      if (piVar4 == (int *)0x0) goto LAB_1068_040a;
      *param_6 = (int)piVar4;
      piVar5 = (int *)*piVar4;
      *(int *)(*piVar4 + 2) = iVar1 + 4;
    }
    puVar7 = (uint *)(piVar5 + *piVar5 * 5 + 2);
    for (puVar6 = (uint *)(piVar5 + 2); (puVar6 < puVar7 && (*puVar6 < param_5));
        puVar6 = puVar6 + 5) {
    }
    if (puVar7 != puVar6) {
      FUN_1010_0932(puVar6 + 5,puVar6,(((int)puVar7 - (int)puVar6) / 10) * 10);
    }
    *puVar6 = param_5;
    puVar6[1] = param_4;
    puVar6[2] = param_3;
    puVar6[3] = param_1;
    puVar6[4] = param_2;
    *piVar5 = *piVar5 + 1;
    uVar3 = 1;
  }
  return uVar3;
}


