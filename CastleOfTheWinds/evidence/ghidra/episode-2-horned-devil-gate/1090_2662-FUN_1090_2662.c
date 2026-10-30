// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:2662; signature and types are provisional.
// Calls: [FUN_1090_2d9c, FUN_1040_1e90, USER::RELEASEDC, FUN_1078_3e0c, FUN_1088_135c, FUN_1090_1cb4, FUN_1040_1f06, GDI::BITBLT, USER::ISWINDOWENABLED, FUN_1010_0b0a, FUN_1010_0a38, USER::GETDC, GDI::CREATEELLIPTICRGN, GDI::DELETEOBJECT]
// Callers: [FUN_1078_278c, FUN_1078_3074, FUN_1078_2d50, FUN_1078_2a66, FUN_1078_2518]

/* WARNING: Removing unreachable block (ram,0x10902c6e) */
/* WARNING: Removing unreachable block (ram,0x10902b1c) */
/* WARNING: Removing unreachable block (ram,0x109029c9) */
/* WARNING: Removing unreachable block (ram,0x10902875) */
/* WARNING: Removing unreachable block (ram,0x1090291f) */
/* WARNING: Removing unreachable block (ram,0x10902a73) */
/* WARNING: Removing unreachable block (ram,0x10902bc5) */
/* WARNING: Removing unreachable block (ram,0x10902d17) */

void __stdcall16far FUN_1090_2662(undefined2 param_1,int param_2,int param_3)

{
  int iVar1;
  int iVar2;
  uint uVar3;
  int unaff_BP;
  undefined2 uVar4;
  undefined2 uVar5;
  bool bVar6;
  long lVar7;
  undefined4 uVar8;
  int iVar9;
  undefined2 uVar10;
  undefined2 uVar11;
  byte local_26;
  byte local_25;
  byte local_24;
  byte local_23;
  byte local_22;
  byte local_21;
  byte local_20;
  byte local_1f;
  int local_1e;
  int local_1c;
  int local_1a;
  int local_18;
  int local_16;
  int local_14;
  undefined2 local_12;
  int local_10;
  int local_e;
  undefined4 local_c;
  uint local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_e = (param_2 - DAT_10d8_3d92) * 0x20;
  local_10 = (param_3 - DAT_10d8_4cee) * 0x20;
  local_12 = FUN_1078_3e0c(param_1);
  local_1e = 0;
  local_1c = 0;
  local_1a = 0;
  local_18 = 0;
  local_14 = 0;
  local_16 = 0;
  if (((DAT_10d8_00b6 != 0) && (DAT_10d8_4fce == '\x01')) &&
     (iVar1 = ISWINDOWENABLED(0x1078,DAT_10d8_4dc6), iVar1 != 0)) {
    uVar4 = 0x32f0;
    iVar2 = GETDC(0x32f0,DAT_10d8_4fc6);
    iVar1 = local_16;
    if (iVar2 != 0) {
      uVar4 = 0x1040;
      local_14 = FUN_1040_1e90(iVar2);
      if (local_14 != 0) {
        uVar4 = 0x1040;
        iVar1 = FUN_1040_1e90(iVar2);
        if (iVar1 != 0) {
          uVar4 = 0x32f0;
          local_1e = CREATEELLIPTICRGN(0x1040,0x14,0x14,0xc);
          if (local_1e != 0) {
            uVar5 = 8;
            uVar4 = 0x32f0;
            local_1c = CREATEELLIPTICRGN(0x32f0,0x18,0x18,8);
            if (local_1c != 0) {
              uVar11 = 4;
              uVar4 = 0x32f0;
              local_1a = CREATEELLIPTICRGN(0x32f0,0x1c,0x1c,4);
              if (local_1a != 0) {
                uVar10 = 0;
                uVar4 = 0x32f0;
                local_18 = CREATEELLIPTICRGN(0x32f0,0x20,0x20,0);
                if (local_18 != 0) {
                  iVar9 = iVar1;
                  BITBLT(0x32f0,0x20,0xcc,local_10,local_e,iVar2,0x20,0x20,0,0);
                  FUN_1010_0a38(&local_26,iVar9,uVar10,uVar11,uVar5);
                  uVar10 = 0;
                  uVar11 = 100;
                  uVar5 = 0;
                  uVar4 = 0x3c;
                  lVar7 = FUN_1010_0b0a(local_26,0,0x3c,0);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_25,uVar4,uVar5);
                  uVar8 = FUN_1010_0b0a(lVar7 + (ulong)local_24,uVar11,uVar10);
                  uVar3 = (uint)uVar8 + (uint)local_23;
                  local_8 = uVar3 + 0xe;
                  local_6 = (int)((ulong)uVar8 >> 0x10) + (uint)CARRY2((uint)uVar8,(uint)local_23) +
                            (uint)(0xfff1 < uVar3);
                  FUN_1090_2d9c(1,local_12,local_1e,local_10,local_e,iVar1,local_14,iVar2);
                  FUN_1010_0a38(&local_22);
                  uVar10 = 0;
                  uVar11 = 100;
                  uVar5 = 0;
                  uVar4 = 0x3c;
                  lVar7 = FUN_1010_0b0a(local_22,0,0x3c,0);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_21,uVar4,uVar5);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_20,uVar11,uVar10);
                  local_c = lVar7 + (ulong)local_1f;
                  if (local_22 < local_26) {
                    local_c = local_c + 0x83d600;
                  }
                  if (local_c < CONCAT22(local_6,local_8)) {
                    FUN_1090_1cb4(local_8 - (int)local_c);
                  }
                  bVar6 = 0xfff1 < local_8;
                  local_8 = local_8 + 0xe;
                  local_6 = local_6 + (uint)bVar6;
                  FUN_1090_2d9c(1,local_12,local_1c,local_10,local_e,iVar1,local_14,iVar2);
                  FUN_1010_0a38(&local_22);
                  uVar10 = 0;
                  uVar11 = 100;
                  uVar5 = 0;
                  uVar4 = 0x3c;
                  lVar7 = FUN_1010_0b0a(local_22,0,0x3c,0);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_21,uVar4,uVar5);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_20,uVar11,uVar10);
                  local_c = lVar7 + (ulong)local_1f;
                  if (local_22 < local_26) {
                    local_c = local_c + 0x83d600;
                  }
                  if (local_c < CONCAT22(local_6,local_8)) {
                    FUN_1090_1cb4(local_8 - (int)local_c);
                  }
                  bVar6 = 0xfff1 < local_8;
                  local_8 = local_8 + 0xe;
                  local_6 = local_6 + (uint)bVar6;
                  FUN_1090_2d9c(1,local_12,local_1a,local_10,local_e,iVar1,local_14,iVar2);
                  FUN_1010_0a38(&local_22);
                  uVar10 = 0;
                  uVar11 = 100;
                  uVar5 = 0;
                  uVar4 = 0x3c;
                  lVar7 = FUN_1010_0b0a(local_22,0,0x3c,0);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_21,uVar4,uVar5);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_20,uVar11,uVar10);
                  local_c = lVar7 + (ulong)local_1f;
                  if (local_22 < local_26) {
                    local_c = local_c + 0x83d600;
                  }
                  if (local_c < CONCAT22(local_6,local_8)) {
                    FUN_1090_1cb4(local_8 - (int)local_c);
                  }
                  bVar6 = 0xfff1 < local_8;
                  local_8 = local_8 + 0xe;
                  local_6 = local_6 + (uint)bVar6;
                  FUN_1090_2d9c(1,local_12,local_18,local_10,local_e,iVar1,local_14,iVar2);
                  FUN_1010_0a38(&local_22);
                  uVar10 = 0;
                  uVar11 = 100;
                  uVar5 = 0;
                  uVar4 = 0x3c;
                  lVar7 = FUN_1010_0b0a(local_22,0,0x3c,0);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_21,uVar4,uVar5);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_20,uVar11,uVar10);
                  local_c = lVar7 + (ulong)local_1f;
                  if (local_22 < local_26) {
                    local_c = local_c + 0x83d600;
                  }
                  if (local_c < CONCAT22(local_6,local_8)) {
                    FUN_1090_1cb4(local_8 - (int)local_c);
                  }
                  bVar6 = 0xfff1 < local_8;
                  local_8 = local_8 + 0xe;
                  local_6 = local_6 + (uint)bVar6;
                  FUN_1090_2d9c(0,local_12,local_18,local_10,local_e,iVar1,local_14,iVar2);
                  FUN_1010_0a38(&local_22);
                  uVar10 = 0;
                  uVar11 = 100;
                  uVar5 = 0;
                  uVar4 = 0x3c;
                  lVar7 = FUN_1010_0b0a(local_22,0,0x3c,0);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_21,uVar4,uVar5);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_20,uVar11,uVar10);
                  local_c = lVar7 + (ulong)local_1f;
                  if (local_22 < local_26) {
                    local_c = local_c + 0x83d600;
                  }
                  if (local_c < CONCAT22(local_6,local_8)) {
                    FUN_1090_1cb4(local_8 - (int)local_c);
                  }
                  bVar6 = 0xfff1 < local_8;
                  local_8 = local_8 + 0xe;
                  local_6 = local_6 + (uint)bVar6;
                  FUN_1090_2d9c(0,local_12,local_1a,local_10,local_e,iVar1,local_14,iVar2);
                  FUN_1010_0a38(&local_22);
                  uVar10 = 0;
                  uVar11 = 100;
                  uVar5 = 0;
                  uVar4 = 0x3c;
                  lVar7 = FUN_1010_0b0a(local_22,0,0x3c,0);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_21,uVar4,uVar5);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_20,uVar11,uVar10);
                  local_c = lVar7 + (ulong)local_1f;
                  if (local_22 < local_26) {
                    local_c = local_c + 0x83d600;
                  }
                  if (local_c < CONCAT22(local_6,local_8)) {
                    FUN_1090_1cb4(local_8 - (int)local_c);
                  }
                  bVar6 = 0xfff1 < local_8;
                  local_8 = local_8 + 0xe;
                  local_6 = local_6 + (uint)bVar6;
                  FUN_1090_2d9c(0,local_12,local_1c,local_10,local_e,iVar1,local_14,iVar2);
                  FUN_1010_0a38(&local_22);
                  uVar10 = 0;
                  uVar11 = 100;
                  uVar5 = 0;
                  uVar4 = 0x3c;
                  lVar7 = FUN_1010_0b0a(local_22,0,0x3c,0);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_21,uVar4,uVar5);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_20,uVar11,uVar10);
                  local_c = lVar7 + (ulong)local_1f;
                  if (local_22 < local_26) {
                    local_c = local_c + 0x83d600;
                  }
                  if (local_c < CONCAT22(local_6,local_8)) {
                    FUN_1090_1cb4(local_8 - (int)local_c);
                  }
                  bVar6 = 0xfff1 < local_8;
                  local_8 = local_8 + 0xe;
                  local_6 = local_6 + (uint)bVar6;
                  FUN_1090_2d9c(0,local_12,local_1e,local_10,local_e,iVar1,local_14,iVar2);
                  FUN_1010_0a38(&local_22);
                  uVar10 = 0;
                  uVar11 = 100;
                  uVar5 = 0;
                  uVar4 = 0x3c;
                  lVar7 = FUN_1010_0b0a(local_22,0,0x3c,0);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_21,uVar4,uVar5);
                  lVar7 = FUN_1010_0b0a(lVar7 + (ulong)local_20,uVar11,uVar10);
                  local_c = lVar7 + (ulong)local_1f;
                  if (local_22 < local_26) {
                    local_c = local_c + 0x83d600;
                  }
                  if (local_c < CONCAT22(local_6,local_8)) {
                    FUN_1090_1cb4(local_8 - (int)local_c);
                  }
                  RELEASEDC(0x1010,iVar2);
                  uVar4 = 0x1088;
                  FUN_1088_135c(0,param_2,param_3);
                }
              }
            }
          }
        }
      }
    }
    if (iVar1 != 0) {
      uVar4 = 0x1040;
      FUN_1040_1f06(iVar1);
    }
    if (local_14 != 0) {
      uVar4 = 0x1040;
      FUN_1040_1f06(local_14);
    }
    uVar5 = uVar4;
    if (local_1e != 0) {
      uVar5 = 0x32f0;
      DELETEOBJECT(uVar4,local_1e);
    }
    uVar4 = uVar5;
    if (local_1c != 0) {
      uVar4 = 0x32f0;
      DELETEOBJECT(uVar5,local_1c);
    }
    uVar5 = uVar4;
    if (local_1a != 0) {
      uVar5 = 0x32f0;
      DELETEOBJECT(uVar4,local_1a);
    }
    if (local_18 != 0) {
      DELETEOBJECT(uVar5,local_18);
    }
  }
  return;
}


