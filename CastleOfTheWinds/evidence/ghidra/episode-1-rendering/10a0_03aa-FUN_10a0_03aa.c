// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:03aa; signature and types are provisional.
// Calls: [FUN_10a0_1620, GDI::SETVIEWPORTEXT, GDI::SETSTRETCHBLTMODE, FUN_10a0_1106, USER::BEGINPAINT, FUN_10a0_137e, USER::GETDC, USER::ENDPAINT, GDI::SETWINDOWEXT, USER::RELEASEDC, FUN_10a0_081a, FUN_10a0_0720, GDI::SETMAPMODE, GDI::DPTOLP]
// Callers: [FUN_10a0_0000]

void __stdcall16far FUN_10a0_03aa(int param_1,undefined2 param_2)

{
  byte *pbVar1;
  undefined1 *puVar2;
  int iVar3;
  uint uVar4;
  int unaff_BP;
  undefined1 *puVar5;
  uint uVar6;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_4a [4];
  uint local_46;
  uint local_44;
  int local_42;
  int local_40;
  uint local_2a;
  uint local_28;
  int local_26;
  int local_24;
  uint local_22;
  uint local_20;
  undefined2 local_1e;
  uint local_1c;
  int local_1a;
  uint local_18;
  uint local_16;
  int local_14;
  uint local_12;
  int local_10;
  uint local_e;
  uint local_c;
  uint local_a;
  uint local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_1e = DAT_10f8_3ce2;
  if (*(int *)(DAT_10f8_0096 * 0x24 + 0x3d86) == 2) {
    local_1e = DAT_10f8_3d00;
  }
  if ((param_1 != 0) && (DAT_10f8_05b2 != 0)) {
    if (DAT_10f8_412c / DAT_10f8_0482 < 8) {
      DAT_10f8_414e = 0;
    }
    else {
      DAT_10f8_414e = DAT_10f8_412c / DAT_10f8_0482 - 8;
    }
    if (DAT_10f8_412e / DAT_10f8_0480 < 8) {
      DAT_10f8_4150 = 0;
    }
    else {
      DAT_10f8_4150 = DAT_10f8_412e / DAT_10f8_0480 - 8;
    }
  }
  local_10 = BEGINPAINT(unaff_CS,local_4a,unaff_SS,param_2);
  if (local_10 != 0) {
    if (param_1 == 0) {
      uVar4 = (int)local_44 >> 0xf;
      local_22 = (((int)((local_44 ^ uVar4) - uVar4) >> 5 ^ uVar4) - uVar4) + DAT_10f8_4be8;
      uVar4 = (int)(local_40 + 0x1fU) >> 0xf;
      local_1c = (((int)((local_40 + 0x1fU ^ uVar4) - uVar4) >> 5 ^ uVar4) - uVar4) + DAT_10f8_4be8;
      uVar4 = (int)local_46 >> 0xf;
      local_20 = (((int)((local_46 ^ uVar4) - uVar4) >> 5 ^ uVar4) - uVar4) + DAT_10f8_3d84;
      uVar4 = (int)(local_42 + 0x1fU) >> 0xf;
      local_18 = (((int)((local_42 + 0x1fU ^ uVar4) - uVar4) >> 5 ^ uVar4) - uVar4) + DAT_10f8_3d84;
    }
    else {
      SETMAPMODE(0x2cf0,8);
      SETWINDOWEXT(0x2cf0,DAT_10f8_0480 << 5,DAT_10f8_0482 << 5);
      SETVIEWPORTEXT(0x2cf0,DAT_10f8_412a,DAT_10f8_4128);
      SETSTRETCHBLTMODE(0x2cf0,3);
      local_2a = local_46;
      local_28 = local_44;
      local_26 = local_42;
      local_24 = local_40;
      DPTOLP(0x2cf0,2,&local_2a,unaff_SS);
      local_22 = (int)local_28 >> 0xf;
      local_22 = ((int)((local_28 ^ local_22) - local_22) >> 5 ^ local_22) - local_22;
      local_1c = (int)(local_24 + 0x1fU) >> 0xf;
      local_1c = ((int)((local_24 + 0x1fU ^ local_1c) - local_1c) >> 5 ^ local_1c) - local_1c;
      uVar4 = (int)local_2a >> 0xf;
      local_20 = (((int)((local_2a ^ uVar4) - uVar4) >> 5 ^ uVar4) - uVar4) + DAT_10f8_3d84;
      local_18 = (int)(local_26 + 0x1fU) >> 0xf;
      local_18 = ((int)((local_26 + 0x1fU ^ local_18) - local_18) >> 5 ^ local_18) - local_18;
    }
    local_c = (local_18 - DAT_10f8_0482 & -(uint)(local_18 < DAT_10f8_0482)) + DAT_10f8_0482;
    FUN_10a0_137e(local_10);
    if (*(int *)(DAT_10f8_0096 * 2 + 0xb1) != 0) {
      puVar5 = (undefined1 *)&DAT_10f8_4104;
      for (iVar3 = 0x20; iVar3 != 0; iVar3 = iVar3 + -1) {
        puVar2 = puVar5;
        puVar5 = puVar5 + 1;
        *puVar2 = 0;
      }
    }
    if (local_22 < local_1c) {
      local_14 = local_22 << 6;
      local_16 = local_22;
      do {
        local_1a = (local_16 - DAT_10f8_4be8) * 0x20;
        uVar4 = local_20;
        if (local_16 < DAT_10f8_0480) {
          local_a = local_20;
          if (local_20 < local_c) {
            do {
              local_6 = (uVar4 + local_14) * 3 + 0xce2;
              iVar3 = local_6;
              uVar6 = uVar4;
              do {
                if ((*(byte *)(iVar3 + 1) & 2) != 0) break;
                iVar3 = iVar3 + 3;
                uVar6 = uVar6 + 1;
              } while (uVar6 < local_c);
              local_12 = uVar4;
              local_a = uVar4;
              if (uVar4 < uVar6) {
                FUN_10a0_081a(DAT_10f8_3ce2,uVar6,uVar4,local_1a + 0x20,local_1a,local_10);
              }
              if (local_c <= uVar6) break;
              local_6 = (local_14 + uVar6) * 3 + 0xce2;
              iVar3 = local_6;
              uVar4 = uVar6;
              do {
                uVar4 = uVar4 + 1;
                if (local_c <= uVar4) break;
                pbVar1 = (byte *)(iVar3 + 4);
                iVar3 = iVar3 + 3;
              } while ((*pbVar1 & 2) != 0);
              local_e = uVar6;
              local_8 = uVar6;
              FUN_10a0_0720(param_1,uVar4,uVar6,local_16,local_10);
              local_a = uVar4;
            } while (uVar4 < local_c);
          }
          uVar4 = local_c;
          if (local_c < local_18) goto LAB_10a0_0675;
        }
        else {
LAB_10a0_0675:
          FUN_10a0_081a(local_1e,local_18,uVar4,local_1a + 0x20,local_1a,local_10);
        }
        local_14 = local_14 + 0x40;
        local_16 = local_16 + 1;
      } while (local_16 < local_1c);
    }
    if (param_1 != 0) {
      FUN_10a0_1106(param_1,local_10);
      if ((((local_22 <= DAT_10f8_4d1c) && (DAT_10f8_4d1c < local_1c)) &&
          (local_20 <= DAT_10f8_4d1d)) && (DAT_10f8_4d1d < local_c)) {
        FUN_10a0_1620(param_1,local_10);
      }
    }
    ENDPAINT(0x10a0,local_4a,unaff_SS);
  }
  if ((param_1 == 0) && (iVar3 = GETDC(0x2cf0,param_2), iVar3 != 0)) {
    FUN_10a0_1106(0,iVar3);
    if (((local_22 <= DAT_10f8_4d1c) && ((DAT_10f8_4d1c < local_1c && (local_20 <= DAT_10f8_4d1d))))
       && (DAT_10f8_4d1d < local_c)) {
      FUN_10a0_1620(0,iVar3);
    }
    RELEASEDC(0x2cf0,iVar3);
  }
  return;
}


