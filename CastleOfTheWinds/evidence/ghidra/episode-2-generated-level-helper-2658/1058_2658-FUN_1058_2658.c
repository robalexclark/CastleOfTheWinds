// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:2658; signature and types are provisional.
// Calls: [FUN_1050_0b7a, FUN_1040_031a, FUN_1058_29d0]
// Callers: [FUN_1058_23bc]

void __stdcall16far FUN_1058_2658(byte param_1,uint param_2,int *param_3)

{
  uint *puVar1;
  int *piVar2;
  uint uVar3;
  uint uVar4;
  int iVar5;
  int iVar6;
  uint *puVar7;
  int unaff_BP;
  undefined2 unaff_SS;
  undefined2 uVar8;
  int *piVar9;
  uint local_22 [6];
  int local_16;
  int local_14;
  int local_12;
  int local_10;
  uint local_e;
  uint *local_c;
  uint local_a;
  uint local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_e = 1;
  local_16 = 0;
  local_14 = 0;
  local_12 = 0;
  local_10 = 1;
  if (0x18 < param_2) {
    param_2 = 0x18;
  }
  if (((param_1 & 6) == 0) && (((param_1 & 8) != 0 || (uVar3 = FUN_1040_031a(100), uVar3 < 0x38))))
  {
    local_12 = 1;
    *(uint *)(*param_3 + 8) = *(uint *)(*param_3 + 8) & 0xfdff | 0x400;
    local_10 = -1;
  }
  else {
    *(uint *)(*param_3 + 8) = *(uint *)(*param_3 + 8) & 0xfbff | 0x200;
  }
  if (param_2 < 5) {
    if (param_2 == 1) {
      param_2 = 2;
    }
    local_22[0] = 0;
    local_22[1] = 1;
    local_22[2] = 1;
    local_22[3] = 1;
    param_2 = param_2 - 2;
    uVar3 = 2;
    goto LAB_1058_27e3;
  }
  if (param_2 < 0xf) {
LAB_1058_270e:
    if ((9 < param_2) || ((7 < param_2 && (uVar3 = FUN_1040_031a(100), uVar3 < 0x19))))
    goto LAB_1058_2726;
  }
  else {
    if (local_12 == 0) {
      local_14 = 1;
      param_2 = param_2 - 10;
      goto LAB_1058_270e;
    }
    param_2 = 0xe;
LAB_1058_2726:
    local_16 = 1;
    param_2 = param_2 - 5;
  }
  uVar3 = local_e;
  if ((6 < param_2) || ((2 < param_2 && (uVar4 = FUN_1040_031a(100), uVar4 < 0x32)))) {
    uVar3 = 2;
  }
  if ((3 < param_2) || ((1 < param_2 && (uVar4 = FUN_1040_031a(100), uVar4 < 0x32)))) {
    uVar3 = uVar3 + 1;
  }
  local_a = 0;
  local_e = uVar3;
  if (uVar3 != 0) {
    do {
      local_c = local_22 + local_a * 2;
      while( true ) {
        iVar6 = FUN_1040_031a(2);
        if (iVar6 == 0) {
          uVar8 = 7;
        }
        else {
          uVar8 = 2;
        }
        local_8 = FUN_1040_031a(uVar8);
        local_6 = 0;
        if (local_c <= local_22) break;
        puVar7 = local_22;
        uVar3 = local_a;
        while (*puVar7 != local_8) {
          puVar7 = puVar7 + 2;
          uVar3 = uVar3 - 1;
          if (uVar3 == 0) goto LAB_1058_27c3;
        }
      }
LAB_1058_27c3:
      *local_c = local_8;
      local_c[1] = 1;
      param_2 = param_2 - 1;
      local_a = local_a + 1;
      uVar3 = local_e;
    } while (local_a < local_e);
  }
LAB_1058_27e3:
  local_e = uVar3;
  while (param_2 != 0) {
    do {
      iVar6 = FUN_1040_031a(uVar3);
    } while (2 < local_22[iVar6 * 2 + 1]);
    local_22[iVar6 * 2 + 1] = local_22[iVar6 * 2 + 1] + 1;
    param_2 = param_2 - 1;
  }
  local_a = param_2;
  puVar7 = local_22;
  if (uVar3 != 0) {
    do {
      iVar6 = *puVar7 * 8;
      iVar6 = FUN_1050_0b7a(0,*(undefined2 *)(iVar6 + 0x293b),*(undefined2 *)(iVar6 + 0x293d),
                            *(int *)(iVar6 + 0x2939) * puVar7[1] * local_10,
                            *(undefined2 *)(iVar6 + 0x2937),3,param_3);
      if (iVar6 == 0) break;
      iVar5 = FUN_1058_29d0(puVar7[1]);
      iVar6 = *param_3;
      puVar1 = (uint *)(iVar6 + 2);
      uVar3 = *puVar1;
      *puVar1 = *puVar1 + iVar5 * 2000;
      piVar2 = (int *)(iVar6 + 4);
      *piVar2 = *piVar2 + (uint)CARRY2(uVar3,iVar5 * 2000);
      puVar7 = puVar7 + 2;
      local_a = local_a + 1;
    } while (local_a < local_e);
  }
  if (local_16 != 0) {
    uVar8 = 3;
    piVar9 = param_3;
    iVar6 = FUN_1040_031a((-(local_12 == 0) & 7U) + 6);
    FUN_1050_0b7a(0,0,0,local_10,*(undefined2 *)(iVar6 * 2 + 0x2917),uVar8,piVar9);
    iVar6 = *param_3;
    puVar1 = (uint *)(iVar6 + 2);
    uVar3 = *puVar1;
    *puVar1 = (uint)((undefined1 *)&DAT_10d8_4e20 + *puVar1);
    piVar2 = (int *)(iVar6 + 4);
    *piVar2 = *piVar2 + (uint)(0xb1df < uVar3);
  }
  if (local_14 != 0) {
    iVar6 = FUN_1040_031a(2);
    iVar6 = iVar6 * 0xc;
    FUN_1050_0b7a(*(undefined2 *)(iVar6 + 0x2977),*(undefined2 *)(iVar6 + 0x2973),
                  *(undefined2 *)(iVar6 + 0x2975),*(undefined2 *)(iVar6 + 0x2971),
                  *(undefined2 *)(iVar6 + 0x296f),*(undefined2 *)(iVar6 + 0x2979),param_3);
    iVar6 = *param_3;
    puVar1 = (uint *)(iVar6 + 2);
    uVar3 = *puVar1;
    *puVar1 = *puVar1 + 40000;
    piVar2 = (int *)(iVar6 + 4);
    *piVar2 = *piVar2 + (uint)(0x63bf < uVar3);
  }
  if (local_12 != 0) {
    iVar6 = *param_3;
    *(undefined2 *)(iVar6 + 4) = 0;
    *(undefined2 *)(iVar6 + 2) = 0;
  }
  return;
}


