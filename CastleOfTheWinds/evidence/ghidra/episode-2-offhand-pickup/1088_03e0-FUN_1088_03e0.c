// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:03e0; signature and types are provisional.
// Calls: [FUN_1088_0850, GDI::SETWINDOWEXT, FUN_1088_13b4, USER::BEGINPAINT, USER::ENDPAINT, FUN_1088_1656, USER::GETDC, USER::RELEASEDC, GDI::SETVIEWPORTEXT, GDI::SETMAPMODE, FUN_1088_113c, GDI::SETSTRETCHBLTMODE, GDI::DPTOLP, FUN_1088_0756]
// Callers: [FUN_1088_0000]

void __stdcall16far FUN_1088_03e0(int param_1,undefined2 param_2)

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
  uStack_4 = 0x10d8;
  local_1e = DAT_10d8_3cf2;
  if (*(int *)(DAT_10d8_0096 * 0x24 + 0x3d96) == 2) {
    local_1e = DAT_10d8_3d10;
  }
  if ((param_1 != 0) && (DAT_10d8_04d6 != 0)) {
    if (DAT_10d8_4232 / DAT_10d8_038a < 8) {
      DAT_10d8_4254 = 0;
    }
    else {
      DAT_10d8_4254 = DAT_10d8_4232 / DAT_10d8_038a - 8;
    }
    if (DAT_10d8_4234 / DAT_10d8_0388 < 8) {
      DAT_10d8_4256 = 0;
    }
    else {
      DAT_10d8_4256 = DAT_10d8_4234 / DAT_10d8_0388 - 8;
    }
  }
  local_10 = BEGINPAINT(unaff_CS,local_4a,unaff_SS,param_2);
  if (local_10 != 0) {
    if (param_1 == 0) {
      uVar4 = (int)local_44 >> 0xf;
      local_22 = (((int)((local_44 ^ uVar4) - uVar4) >> 5 ^ uVar4) - uVar4) + DAT_10d8_4cee;
      uVar4 = (int)(local_40 + 0x1fU) >> 0xf;
      local_1c = (((int)((local_40 + 0x1fU ^ uVar4) - uVar4) >> 5 ^ uVar4) - uVar4) + DAT_10d8_4cee;
      uVar4 = (int)local_46 >> 0xf;
      local_20 = (((int)((local_46 ^ uVar4) - uVar4) >> 5 ^ uVar4) - uVar4) + DAT_10d8_3d92;
      uVar4 = (int)(local_42 + 0x1fU) >> 0xf;
      local_18 = (((int)((local_42 + 0x1fU ^ uVar4) - uVar4) >> 5 ^ uVar4) - uVar4) + DAT_10d8_3d92;
    }
    else {
      SETMAPMODE(0x32f0,8);
      SETWINDOWEXT(0x32f0,DAT_10d8_0388 << 5,DAT_10d8_038a << 5);
      SETVIEWPORTEXT(0x32f0,DAT_10d8_4230,DAT_10d8_422e);
      SETSTRETCHBLTMODE(0x32f0,3);
      local_2a = local_46;
      local_28 = local_44;
      local_26 = local_42;
      local_24 = local_40;
      DPTOLP(0x32f0,2,&local_2a,unaff_SS);
      local_22 = (int)local_28 >> 0xf;
      local_22 = ((int)((local_28 ^ local_22) - local_22) >> 5 ^ local_22) - local_22;
      local_1c = (int)(local_24 + 0x1fU) >> 0xf;
      local_1c = ((int)((local_24 + 0x1fU ^ local_1c) - local_1c) >> 5 ^ local_1c) - local_1c;
      uVar4 = (int)local_2a >> 0xf;
      local_20 = (((int)((local_2a ^ uVar4) - uVar4) >> 5 ^ uVar4) - uVar4) + DAT_10d8_3d92;
      local_18 = (int)(local_26 + 0x1fU) >> 0xf;
      local_18 = ((int)((local_26 + 0x1fU ^ local_18) - local_18) >> 5 ^ local_18) - local_18;
    }
    local_c = (local_18 - DAT_10d8_038a & -(uint)(local_18 < DAT_10d8_038a)) + DAT_10d8_038a;
    FUN_1088_13b4(local_10);
    if (*(int *)(DAT_10d8_0096 * 2 + 0x21) != 0) {
      puVar5 = (undefined1 *)&DAT_10d8_41f6;
      for (iVar3 = 0x34; iVar3 != 0; iVar3 = iVar3 + -1) {
        puVar2 = puVar5;
        puVar5 = puVar5 + 1;
        *puVar2 = 0;
      }
    }
    if (local_22 < local_1c) {
      local_14 = local_22 << 6;
      local_16 = local_22;
      do {
        local_1a = (local_16 - DAT_10d8_4cee) * 0x20;
        uVar4 = local_20;
        if (local_16 < DAT_10d8_0388) {
          local_a = local_20;
          if (local_20 < local_c) {
            do {
              local_6 = (uVar4 + local_14) * 3 + 0xcf2;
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
                FUN_1088_0850(DAT_10d8_3cf2,uVar6,uVar4,local_1a + 0x20,local_1a,local_10);
              }
              if (local_c <= uVar6) break;
              local_6 = (local_14 + uVar6) * 3 + 0xcf2;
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
              FUN_1088_0756(param_1,uVar4,uVar6,local_16,local_10);
              local_a = uVar4;
            } while (uVar4 < local_c);
          }
          uVar4 = local_c;
          if (local_c < local_18) goto LAB_1088_06ab;
        }
        else {
LAB_1088_06ab:
          FUN_1088_0850(local_1e,local_18,uVar4,local_1a + 0x20,local_1a,local_10);
        }
        local_14 = local_14 + 0x40;
        local_16 = local_16 + 1;
      } while (local_16 < local_1c);
    }
    if (param_1 != 0) {
      FUN_1088_113c(param_1,local_10);
      if ((((local_22 <= DAT_10d8_4e22) && (DAT_10d8_4e22 < local_1c)) &&
          (local_20 <= DAT_10d8_4e23)) && (DAT_10d8_4e23 < local_c)) {
        FUN_1088_1656(param_1,local_10);
      }
    }
    ENDPAINT(0x1088,local_4a,unaff_SS);
  }
  if ((param_1 == 0) && (iVar3 = GETDC(0x32f0,param_2), iVar3 != 0)) {
    FUN_1088_113c(0,iVar3);
    if (((local_22 <= DAT_10d8_4e22) && ((DAT_10d8_4e22 < local_1c && (local_20 <= DAT_10d8_4e23))))
       && (DAT_10d8_4e23 < local_c)) {
      FUN_1088_1656(0,iVar3);
    }
    RELEASEDC(0x32f0,iVar3);
  }
  return;
}


