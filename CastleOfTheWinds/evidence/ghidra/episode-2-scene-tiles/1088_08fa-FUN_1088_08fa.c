// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:08fa; signature and types are provisional.
// Calls: [GDI::STRETCHBLT, KERNEL::LOCALLOCK, FUN_1088_08fa, USER::FILLRECT, FUN_1040_1626, KERNEL::LOCALUNLOCK, FUN_1040_1e90, USER::DRAWICON, FUN_1078_3e0c, FUN_1088_0ef2, FUN_1088_1006, FUN_1088_1414, FUN_1040_1f06, USER::SETRECT, FUN_1088_0f7c, FUN_1088_2334, FUN_1050_0caa, FUN_1078_5210, FUN_1088_12b8, FUN_1088_2426, FUN_1088_0e74]
// Callers: [FUN_1088_08fa, FUN_1088_089e, FUN_1090_3808]

void __stdcall16far
FUN_1088_08fa(int param_1,int param_2,uint param_3,undefined2 param_4,byte *param_5)

{
  char cVar1;
  byte bVar2;
  uint uVar3;
  int iVar4;
  uint uVar5;
  byte *pbVar6;
  int unaff_BP;
  int iVar7;
  undefined2 uVar8;
  undefined2 uVar9;
  undefined2 unaff_SS;
  undefined1 local_24 [8];
  int *local_1c;
  int local_1a;
  int local_18;
  int local_16;
  int local_14;
  int local_12;
  uint local_10;
  uint local_e;
  int local_c;
  int local_a;
  int local_8;
  byte *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_12 = 0;
  local_1c = (int *)0x0;
  local_1a = 0;
  local_10 = param_3 & 4;
  uVar3 = (int)(param_5 + -0xcf2) / 3;
  uVar5 = (int)uVar3 >> 0xf;
  local_16 = ((int)((uVar3 ^ uVar5) - uVar5) >> 6 ^ uVar5) - uVar5;
  local_14 = (int)uVar3 % 0x40;
  local_6 = (byte *)(uint)param_5[2];
  if (local_6 != (byte *)0x0) {
    local_12 = ((undefined2 *)&DAT_10d8_4a66)[(int)local_6];
    local_1c = (int *)LOCALLOCK();
    if ((*local_1c != 0) && ((param_3 & 6) == 0)) {
      local_8 = *(int *)*local_1c;
      iVar4 = FUN_1040_1626(local_10,local_14,local_16,local_8);
      if ((iVar4 != 0) && (iVar4 = FUN_1078_5210(local_8), iVar4 != 0)) {
        iVar4 = FUN_1040_1e90(param_4);
        if (iVar4 == 0) {
          return;
        }
        uVar9 = 0x1040;
        local_6 = (byte *)FUN_1040_1e90(param_4);
        if (local_6 == (byte *)0x0) {
          FUN_1040_1f06(iVar4);
          return;
        }
        if ((param_3 & 1) == 0) {
          FUN_1088_08fa(0,0,param_3 | 2,iVar4,param_5);
        }
        else {
          SETRECT(0x1040,0x20,0x20,0,0,local_24);
          uVar9 = 0x32f0;
          FILLRECT(0x32f0,DAT_10d8_3cf2,local_24,unaff_SS);
        }
        STRETCHBLT(uVar9,0x20,0xcc,0x20,0xffe0,0,0x1f,iVar4,0x20,0x20,0,0);
        if (local_10 == 0) {
          *(byte *)(local_8 + 0xb) = *(byte *)(local_8 + 0xb) | 1;
        }
        uVar9 = 0x1078;
        iVar7 = FUN_1078_3e0c(*(undefined1 *)(local_8 + 1));
        if (iVar7 != 0) {
          uVar9 = 0x32f0;
          DRAWICON(0x1078,iVar7,0,0);
        }
        STRETCHBLT(uVar9,0x20,0xcc,0x20,0xffe0,0,0x1f,local_6,0x20,0x20,param_1,param_2);
        FUN_1040_1f06(iVar4);
        uVar9 = 0x1040;
        FUN_1040_1f06(local_6);
        goto LAB_1088_0e5f;
      }
    }
  }
  uVar3 = *(byte *)((uint)*param_5 * 4 + 0xf5) & 0x7f;
  iVar4 = *(int *)(uVar3 * 2 + 0x3d0e);
  if (iVar4 != 0) {
    if (DAT_10d8_04d8 != 0) {
      FUN_1088_1414(uVar3,param_4);
    }
    SETRECT(0x1088,param_1 + 0x20,param_2 + 0x20,param_1,param_2,local_24);
    FILLRECT(0x32f0,iVar4,local_24,unaff_SS);
  }
  if ((local_10 == 0) || (DAT_10d8_04d6 == 0)) {
    cVar1 = *(char *)((uint)*param_5 * 4 + 0xf7);
    if ((((cVar1 == '!') ||
         ((((cVar1 == '#' || (cVar1 == '%')) || (cVar1 == '\'')) ||
          ((cVar1 == '0' || (cVar1 == '2')))))) || (cVar1 == '4')) || (cVar1 == '6')) {
      FUN_1088_2426(param_5,param_1,param_2,param_4);
    }
    else {
      local_1a = FUN_1088_12b8(param_5);
      if (local_1a != 0) {
        DRAWICON(0x1088,local_1a,param_1,param_2);
      }
    }
  }
  else {
    cVar1 = *(char *)((uint)*param_5 * 4 + 0xf8);
    if ((cVar1 != '\x01') || ((param_5[1] & 0x10) == 0)) {
      FUN_1088_2334(cVar1,param_1,param_2,param_4);
    }
  }
  bVar2 = *(byte *)((uint)*param_5 * 4 + 0xf6);
  uVar3 = bVar2 & 0x3f;
  if ((bVar2 & 0x3f) != 0) {
    if ((*param_5 < 0x67) || (0x80 < *param_5)) {
      local_e = uVar3;
      if (((local_10 == 0) || (DAT_10d8_04d6 == 0)) &&
         ((local_6 = (byte *)((undefined2 *)&DAT_10d8_4d76)[uVar3], local_6 != (byte *)0x0 &&
          (2 < DAT_10d8_4236)))) {
        FUN_1088_0e74(local_6,param_1,param_2,param_4);
      }
    }
    else {
      local_18 = *param_5 - 0x67;
      local_e = *(byte *)(*param_5 + 0x411f) - 0x30;
      if (*(int *)((undefined1 *)&DAT_10d8_41f6 + local_18 * 2) == 0) {
        local_8 = local_14;
        local_a = local_16;
        if (*(byte *)((local_16 * 0x40 + local_14) * 3 + 0xc32) == *param_5) {
          local_6 = (byte *)((local_16 * 0x40 + local_14) * 3 + 0xc32);
          pbVar6 = local_6;
          do {
            local_a = local_a + -1;
            pbVar6 = pbVar6 + -0xc0;
          } while (*pbVar6 == *param_5);
        }
        if (*(byte *)((local_a * 0x40 + local_14) * 3 + 0xcef) == *param_5) {
          local_6 = (byte *)((local_a * 0x40 + local_14) * 3 + 0xcef);
          pbVar6 = local_6;
          do {
            local_8 = local_8 + -1;
            pbVar6 = pbVar6 + -3;
          } while (*pbVar6 == *param_5);
        }
        iVar7 = (local_8 - DAT_10d8_3d92) * 0x20;
        iVar4 = (local_a - DAT_10d8_4cee) * 0x20;
        local_c = *(int *)(DAT_10d8_0096 * 2 + 0x21) + local_18 * 3;
        if (*(char *)(local_c + 2) == '\0') {
          FUN_1088_0e74(((undefined2 *)&DAT_10d8_4ef4)[local_e],iVar4,iVar7,param_4);
        }
        else if (*(char *)(local_c + 2) == '\x02') {
          FUN_1088_0f7c(((undefined2 *)&DAT_10d8_4ef4)[local_e],iVar4,iVar7,param_4);
        }
        else if (*(char *)(local_c + 2) == '\x01') {
          FUN_1088_0ef2(((undefined2 *)&DAT_10d8_4ef4)[local_e],iVar4,iVar7,param_4);
        }
        else {
          FUN_1088_1006(((undefined2 *)&DAT_10d8_4ef4)[local_e],iVar4,iVar7,param_4);
        }
        *(undefined2 *)((undefined1 *)&DAT_10d8_41f6 + local_18 * 2) = 1;
      }
    }
  }
  uVar9 = 0x1088;
  if (local_1c != (int *)0x0) {
    if ((local_1c[1] != 0) && ((param_3 & 1) == 0)) {
      iVar4 = *(int *)local_1c[1];
      if ((local_10 == 0) || (DAT_10d8_04d6 == 0)) {
        if (*(uint *)(iVar4 + 0x24) < 2) {
          uVar8 = uVar9;
          if (*(int *)(iVar4 + 0x24) == 1) {
            uVar9 = *(undefined2 *)*(undefined2 *)(iVar4 + 0x2b);
            goto LAB_1088_0dc1;
          }
        }
        else {
          uVar9 = 0;
LAB_1088_0dc1:
          local_1a = FUN_1050_0caa(uVar9);
          uVar8 = 0x1050;
        }
        uVar9 = uVar8;
        if (local_1a != 0) {
          uVar9 = 0x32f0;
          DRAWICON(uVar8,local_1a,param_1,param_2);
        }
      }
      else if (*(int *)(iVar4 + 0x24) != 0) {
        FUN_1088_2334(9,param_1,param_2,param_4);
      }
    }
    if ((*local_1c != 0) && ((param_3 & 2) == 0)) {
      local_6 = (byte *)*(undefined2 *)*local_1c;
      uVar9 = 0x1040;
      iVar4 = FUN_1040_1626(local_10,local_14,local_16,local_6);
      if (iVar4 != 0) {
        if (local_10 == 0) {
          local_6[0xb] = local_6[0xb] | 1;
        }
        else if (DAT_10d8_04d6 != 0) {
          FUN_1088_2334(10,param_1,param_2,param_4);
          goto LAB_1088_0e59;
        }
        uVar9 = 0x1078;
        iVar4 = FUN_1078_3e0c(local_6[1]);
        if (iVar4 != 0) {
          uVar9 = 0x32f0;
          DRAWICON(0x1078,iVar4,param_1,param_2);
        }
      }
    }
  }
LAB_1088_0e59:
  if (local_12 == 0) {
    return;
  }
LAB_1088_0e5f:
  LOCALUNLOCK(uVar9,local_12);
  return;
}


