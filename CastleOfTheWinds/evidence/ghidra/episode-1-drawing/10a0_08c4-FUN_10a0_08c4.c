// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:08c4; signature and types are provisional.
// Calls: [FUN_10a0_1282, USER::SETRECT, USER::FILLRECT, FUN_1058_1628, FUN_10a0_22b4, KERNEL::LOCALLOCK, FUN_1090_2d46, FUN_10a0_08c4, FUN_1090_1c4c, FUN_10a0_0e3e, FUN_10a0_23a6, FUN_1058_1f08, FUN_10a0_0f46, USER::DRAWICON, FUN_10a0_13de, FUN_1058_1e92, FUN_10a0_0ebc, GDI::STRETCHBLT, FUN_10a0_0fd0, FUN_1068_0cac, KERNEL::LOCALUNLOCK]
// Callers: [FUN_10a8_3854, FUN_10a0_0868, FUN_10a0_08c4]

void __stdcall16far
FUN_10a0_08c4(int param_1,int param_2,uint param_3,undefined2 param_4,byte *param_5)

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
  uStack_4 = 0x10f8;
  local_12 = 0;
  local_1c = (int *)0x0;
  local_1a = 0;
  local_10 = param_3 & 4;
  uVar3 = (int)(param_5 + -0xce2) / 3;
  uVar5 = (int)uVar3 >> 0xf;
  local_16 = ((int)((uVar3 ^ uVar5) - uVar5) >> 6 ^ uVar5) - uVar5;
  local_14 = (int)uVar3 % 0x40;
  local_6 = (byte *)(uint)param_5[2];
  if (local_6 != (byte *)0x0) {
    local_12 = ((undefined2 *)&DAT_10f8_4960)[(int)local_6];
    local_1c = (int *)LOCALLOCK();
    if ((*local_1c != 0) && ((param_3 & 6) == 0)) {
      local_8 = *(int *)*local_1c;
      iVar4 = FUN_1058_1628(local_10,local_14,local_16,local_8);
      if ((iVar4 != 0) && (iVar4 = FUN_1090_2d46(local_8), iVar4 != 0)) {
        iVar4 = FUN_1058_1e92(param_4);
        if (iVar4 == 0) {
          return;
        }
        uVar9 = 0x1058;
        local_6 = (byte *)FUN_1058_1e92(param_4);
        if (local_6 == (byte *)0x0) {
          FUN_1058_1f08(iVar4);
          return;
        }
        if ((param_3 & 1) == 0) {
          FUN_10a0_08c4(0,0,param_3 | 2,iVar4,param_5);
        }
        else {
          SETRECT(0x1058,0x20,0x20,0,0,local_24);
          uVar9 = 0x2cf0;
          FILLRECT(0x2cf0,DAT_10f8_3ce2,local_24,unaff_SS);
        }
        STRETCHBLT(uVar9,0x20,0xcc,0x20,0xffe0,0,0x1f,iVar4,0x20,0x20,0,0);
        if (local_10 == 0) {
          *(byte *)(local_8 + 0xb) = *(byte *)(local_8 + 0xb) | 1;
        }
        uVar9 = 0x1090;
        iVar7 = FUN_1090_1c4c(*(undefined1 *)(local_8 + 1));
        if (iVar7 != 0) {
          uVar9 = 0x2cf0;
          DRAWICON(0x1090,iVar7,0,0);
        }
        STRETCHBLT(uVar9,0x20,0xcc,0x20,0xffe0,0,0x1f,local_6,0x20,0x20,param_1,param_2);
        FUN_1058_1f08(iVar4);
        uVar9 = 0x1058;
        FUN_1058_1f08(local_6);
        goto LAB_10a0_0e29;
      }
    }
  }
  uVar3 = *(byte *)((uint)*param_5 * 4 + 0x10d) & 0x7f;
  iVar4 = *(int *)(uVar3 * 2 + 0x3cfe);
  if (iVar4 != 0) {
    if (DAT_10f8_05b4 != 0) {
      FUN_10a0_13de(uVar3,param_4);
    }
    SETRECT(0x10a0,param_1 + 0x20,param_2 + 0x20,param_1,param_2,local_24);
    FILLRECT(0x2cf0,iVar4,local_24,unaff_SS);
  }
  if ((local_10 == 0) || (DAT_10f8_05b2 == 0)) {
    cVar1 = *(char *)((uint)*param_5 * 4 + 0x10f);
    if ((((cVar1 == '!') ||
         ((((cVar1 == '#' || (cVar1 == '%')) || (cVar1 == '\'')) ||
          ((cVar1 == '0' || (cVar1 == '2')))))) || (cVar1 == '4')) || (cVar1 == '6')) {
      FUN_10a0_23a6(param_5,param_1,param_2,param_4);
    }
    else {
      local_1a = FUN_10a0_1282(param_5);
      if (local_1a != 0) {
        DRAWICON(0x10a0,local_1a,param_1,param_2);
      }
    }
  }
  else {
    cVar1 = *(char *)((uint)*param_5 * 4 + 0x110);
    if ((cVar1 != '\x01') || ((param_5[1] & 0x10) == 0)) {
      FUN_10a0_22b4(cVar1,param_1,param_2,param_4);
    }
  }
  bVar2 = *(byte *)((uint)*param_5 * 4 + 0x10e);
  uVar3 = bVar2 & 0x3f;
  if ((bVar2 & 0x3f) != 0) {
    if ((*param_5 < 0x67) || (0x76 < *param_5)) {
      local_e = uVar3;
      if (((local_10 == 0) || (DAT_10f8_05b2 == 0)) &&
         ((local_6 = (byte *)((undefined2 *)&DAT_10f8_4c70)[uVar3], local_6 != (byte *)0x0 &&
          (2 < DAT_10f8_4130)))) {
        FUN_10a0_0e3e(local_6,param_1,param_2,param_4);
      }
    }
    else {
      local_18 = *param_5 - 0x67;
      local_e = *(byte *)(*param_5 + 0x4037) - 0x30;
      if (*(int *)((undefined1 *)&DAT_10f8_4104 + local_18 * 2) == 0) {
        local_8 = local_14;
        local_a = local_16;
        if (*(byte *)((local_16 * 0x40 + local_14) * 3 + 0xc22) == *param_5) {
          local_6 = (byte *)((local_16 * 0x40 + local_14) * 3 + 0xc22);
          pbVar6 = local_6;
          do {
            local_a = local_a + -1;
            pbVar6 = pbVar6 + -0xc0;
          } while (*pbVar6 == *param_5);
        }
        if (*(byte *)((local_a * 0x40 + local_14) * 3 + 0xcdf) == *param_5) {
          local_6 = (byte *)((local_a * 0x40 + local_14) * 3 + 0xcdf);
          pbVar6 = local_6;
          do {
            local_8 = local_8 + -1;
            pbVar6 = pbVar6 + -3;
          } while (*pbVar6 == *param_5);
        }
        iVar7 = (local_8 - DAT_10f8_3d84) * 0x20;
        iVar4 = (local_a - DAT_10f8_4be8) * 0x20;
        local_c = *(int *)(DAT_10f8_0096 * 2 + 0xb1) + local_18 * 3;
        if (*(char *)(local_c + 2) == '\0') {
          FUN_10a0_0e3e(((undefined2 *)&DAT_10f8_4dee)[local_e],iVar4,iVar7,param_4);
        }
        else if (*(char *)(local_c + 2) == '\x02') {
          FUN_10a0_0f46(((undefined2 *)&DAT_10f8_4dee)[local_e],iVar4,iVar7,param_4);
        }
        else if (*(char *)(local_c + 2) == '\x01') {
          FUN_10a0_0ebc(((undefined2 *)&DAT_10f8_4dee)[local_e],iVar4,iVar7,param_4);
        }
        else {
          FUN_10a0_0fd0(((undefined2 *)&DAT_10f8_4dee)[local_e],iVar4,iVar7,param_4);
        }
        *(undefined2 *)((undefined1 *)&DAT_10f8_4104 + local_18 * 2) = 1;
      }
    }
  }
  uVar9 = 0x10a0;
  if (local_1c != (int *)0x0) {
    if ((local_1c[1] != 0) && ((param_3 & 1) == 0)) {
      iVar4 = *(int *)local_1c[1];
      if ((local_10 == 0) || (DAT_10f8_05b2 == 0)) {
        if (*(uint *)(iVar4 + 0x24) < 2) {
          uVar8 = uVar9;
          if (*(int *)(iVar4 + 0x24) == 1) {
            uVar9 = *(undefined2 *)*(undefined2 *)(iVar4 + 0x2b);
            goto LAB_10a0_0d8b;
          }
        }
        else {
          uVar9 = 0;
LAB_10a0_0d8b:
          local_1a = FUN_1068_0cac(uVar9);
          uVar8 = 0x1068;
        }
        uVar9 = uVar8;
        if (local_1a != 0) {
          uVar9 = 0x2cf0;
          DRAWICON(uVar8,local_1a,param_1,param_2);
        }
      }
      else if (*(int *)(iVar4 + 0x24) != 0) {
        FUN_10a0_22b4(9,param_1,param_2,param_4);
      }
    }
    if ((*local_1c != 0) && ((param_3 & 2) == 0)) {
      local_6 = (byte *)*(undefined2 *)*local_1c;
      uVar9 = 0x1058;
      iVar4 = FUN_1058_1628(local_10,local_14,local_16,local_6);
      if (iVar4 != 0) {
        if (local_10 == 0) {
          local_6[0xb] = local_6[0xb] | 1;
        }
        else if (DAT_10f8_05b2 != 0) {
          FUN_10a0_22b4(10,param_1,param_2,param_4);
          goto LAB_10a0_0e23;
        }
        uVar9 = 0x1090;
        iVar4 = FUN_1090_1c4c(local_6[1]);
        if (iVar4 != 0) {
          uVar9 = 0x2cf0;
          DRAWICON(0x1090,iVar4,param_1,param_2);
        }
      }
    }
  }
LAB_10a0_0e23:
  if (local_12 == 0) {
    return;
  }
LAB_10a0_0e29:
  LOCALUNLOCK(uVar9,local_12);
  return;
}


