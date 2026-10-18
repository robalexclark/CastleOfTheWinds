// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:1602; signature and types are provisional.
// Calls: [FUN_1058_1f08, FUN_10a8_1daa, USER::SETRECT, FUN_1010_0b0a, USER::GETDC, GDI::SELECTOBJECT, FUN_1010_0a38, GDI::SETSTRETCHBLTMODE, GDI::CREATECOMPATIBLEBITMAP, FUN_10a8_1cb4, USER::INVALIDATERECT, FUN_10a0_1e02, FUN_1058_1e92, GDI::BITBLT, USER::LOADICON, GDI::DELETEOBJECT, USER::RELEASEDC, USER::LOADBITMAP]
// Callers: [FUN_10a8_0808, FUN_1090_27de]

/* WARNING: Removing unreachable block (ram,0x10a81b41) */
/* WARNING: Removing unreachable block (ram,0x10a819c7) */
/* WARNING: Removing unreachable block (ram,0x10a81908) */
/* WARNING: Removing unreachable block (ram,0x10a81a82) */
/* WARNING: Removing unreachable block (ram,0x10a81bf6) */

void __stdcall16far
FUN_10a8_1602(undefined2 param_1,uint param_2,uint param_3,uint param_4,uint param_5)

{
  int iVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  uint uVar5;
  uint uVar6;
  int unaff_BP;
  undefined2 uVar7;
  undefined2 uVar8;
  undefined2 unaff_SS;
  bool bVar9;
  long lVar10;
  undefined4 uVar11;
  undefined2 uVar12;
  undefined2 uVar13;
  int iVar14;
  int iVar15;
  undefined1 local_2e [8];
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
  int local_12;
  int local_10;
  undefined4 local_e;
  int local_a;
  uint local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_1c = 0;
  local_1e = 0;
  local_1a = 0;
  local_16 = 0;
  local_14 = 0;
  if (DAT_10f8_00b6 == 0) {
    return;
  }
  uVar7 = 0x2cf0;
  local_a = GETDC();
  if (local_a == 0) {
    return;
  }
  uVar8 = 0x10a8;
  iVar2 = local_6;
  switch(param_1) {
  case 0:
    iVar2 = 0xee;
    uVar7 = uVar8;
    break;
  case 4:
    local_1c = LOADBITMAP(0x10a8,0x11,0);
    uVar8 = 0x2cf0;
    local_1e = LOADBITMAP(0x2cf0,0x12,0);
  case 1:
    iVar2 = 0xe6;
    uVar7 = uVar8;
    break;
  case 5:
    local_1c = LOADBITMAP(0x10a8,0x10,0);
    uVar8 = 0x2cf0;
    local_1e = LOADBITMAP(0x2cf0,0xf,0);
  case 2:
    iVar2 = 0xea;
    uVar7 = uVar8;
    break;
  case 6:
    local_1c = LOADBITMAP(0x10a8,9,0);
    uVar8 = 0x2cf0;
    local_1e = LOADBITMAP(0x2cf0,0xf,0);
  case 3:
    iVar2 = 0xe2;
    uVar7 = uVar8;
  }
  uVar5 = (int)(param_3 - param_5) >> 0xf;
  uVar6 = (int)(param_2 - param_4) >> 0xf;
  if ((int)((param_2 - param_4 ^ uVar6) - uVar6) < (int)((param_3 - param_5 ^ uVar5) - uVar5)) {
    if (param_5 < param_3) {
      iVar1 = 3;
    }
    else {
      iVar1 = 2;
    }
  }
  else if (param_4 < param_2) {
    iVar1 = 1;
  }
  else {
    iVar1 = 0;
  }
  uVar8 = 0x2cf0;
  local_e._2_2_ = LOADICON(uVar7,iVar2 + iVar1,0);
  if (local_e._2_2_ != 0) {
    uVar8 = 0x10a0;
    FUN_10a0_1e02(param_2,param_3,param_4,param_5,local_e._2_2_,local_a);
  }
  iVar2 = local_14;
  iVar1 = local_16;
  local_e = CONCAT22(local_e._2_2_,(int)local_e);
  if ((local_1c == 0) || (local_e = CONCAT22(local_e._2_2_,(int)local_e), local_1e == 0)) {
LAB_10a8_1c15:
    if (local_1c != 0) {
      SETRECT(uVar8,((param_3 - DAT_10f8_4be8) + 2) * 0x20,((param_2 - DAT_10f8_3d84) + 2) * 0x20,
              ((param_3 - DAT_10f8_4be8) + -1) * 0x20,((param_2 - DAT_10f8_3d84) + -1) * 0x20,
              local_2e);
      uVar8 = 0x2cf0;
      INVALIDATERECT(0x2cf0,0,local_2e,unaff_SS,DAT_10f8_4eae);
    }
    uVar7 = uVar8;
    if (local_1a != 0) {
      uVar7 = 0x2cf0;
      DELETEOBJECT(uVar8,local_1a);
    }
LAB_10a8_1c6b:
    if (iVar2 != 0) {
      uVar7 = 0x1058;
      FUN_1058_1f08(iVar2);
    }
  }
  else {
    uVar7 = 0x1058;
    iVar1 = FUN_1058_1e92(local_a);
    if (iVar1 == 0) goto LAB_10a8_1c7f;
    uVar7 = 0x1058;
    iVar2 = FUN_1058_1e92(local_a);
    if (iVar2 != 0) {
      uVar7 = 0x2cf0;
      local_1a = CREATECOMPATIBLEBITMAP(0x1058,0x60,0x60);
      if (local_1a != 0) {
        iVar15 = iVar2;
        local_18 = SELECTOBJECT(0x2cf0,local_1a);
        iVar14 = local_a;
        SETSTRETCHBLTMODE(0x2cf0,3);
        iVar4 = iVar2;
        SETSTRETCHBLTMODE(0x2cf0,3);
        local_10 = (param_3 - DAT_10f8_4be8) * 0x20;
        local_12 = (param_2 - DAT_10f8_3d84) * 0x20;
        iVar3 = iVar2;
        BITBLT(0x2cf0,0x20,0xcc,local_10 + -0x20,local_12 + -0x20,local_a,0x60,0x60,0,0);
        FUN_1010_0a38(&local_26,iVar3,iVar4,iVar14,iVar15);
        uVar13 = 0;
        uVar12 = 100;
        uVar8 = 0;
        uVar7 = 0x3c;
        lVar10 = FUN_1010_0b0a(local_26,0,0x3c,0);
        lVar10 = FUN_1010_0b0a(lVar10 + (ulong)local_25,uVar7,uVar8);
        uVar11 = FUN_1010_0b0a(lVar10 + (ulong)local_24,uVar12,uVar13);
        uVar5 = (uint)uVar11 + (uint)local_23;
        local_8 = uVar5 + 0xe;
        local_6 = (int)((ulong)uVar11 >> 0x10) + (uint)CARRY2((uint)uVar11,(uint)local_23) +
                  (uint)(0xfff1 < uVar5);
        iVar3 = local_12 + -0x20;
        iVar4 = local_10 + -0x20;
        FUN_10a8_1daa(0x60,0x60,iVar4,iVar3,0x20,0x20,0x20,0x20,0x60,0x60,0,0,local_1c,local_1e,
                      iVar2,iVar1,local_a);
        FUN_1010_0a38(&local_22);
        uVar13 = 0;
        uVar12 = 100;
        uVar8 = 0;
        uVar7 = 0x3c;
        lVar10 = FUN_1010_0b0a(local_22,0,0x3c,0);
        lVar10 = FUN_1010_0b0a(lVar10 + (ulong)local_21,uVar7,uVar8);
        lVar10 = FUN_1010_0b0a(lVar10 + (ulong)local_20,uVar12,uVar13);
        local_e = lVar10 + (ulong)local_1f;
        if (local_22 < local_26) {
          local_e = local_e + 0x83d600;
        }
        if (local_e < CONCAT22(local_6,local_8)) {
          FUN_10a8_1cb4(local_8 - (int)local_e);
        }
        bVar9 = 0xfff1 < local_8;
        local_8 = local_8 + 0xe;
        local_6 = local_6 + (uint)bVar9;
        FUN_10a8_1daa(0x60,0x60,iVar4,iVar3,0x30,0x30,0x18,0x18,0xffa0,0xffa0,0x5f,0x5f,local_1c,
                      local_1e,iVar2,iVar1,local_a);
        FUN_1010_0a38(&local_22);
        uVar13 = 0;
        uVar12 = 100;
        uVar8 = 0;
        uVar7 = 0x3c;
        lVar10 = FUN_1010_0b0a(local_22,0,0x3c,0);
        lVar10 = FUN_1010_0b0a(lVar10 + (ulong)local_21,uVar7,uVar8);
        lVar10 = FUN_1010_0b0a(lVar10 + (ulong)local_20,uVar12,uVar13);
        local_e = lVar10 + (ulong)local_1f;
        if (local_22 < local_26) {
          local_e = local_e + 0x83d600;
        }
        if (local_e < CONCAT22(local_6,local_8)) {
          FUN_10a8_1cb4(local_8 - (int)local_e);
        }
        bVar9 = 0xfff1 < local_8;
        local_8 = local_8 + 0xe;
        local_6 = local_6 + (uint)bVar9;
        FUN_10a8_1daa(0x60,0x60,iVar4,iVar3,0x40,0x40,0x10,0x10,0x60,0x60,0,0,local_1c,local_1e,
                      iVar2,iVar1,local_a);
        FUN_1010_0a38(&local_22);
        uVar13 = 0;
        uVar12 = 100;
        uVar8 = 0;
        uVar7 = 0x3c;
        lVar10 = FUN_1010_0b0a(local_22,0,0x3c,0);
        lVar10 = FUN_1010_0b0a(lVar10 + (ulong)local_21,uVar7,uVar8);
        lVar10 = FUN_1010_0b0a(lVar10 + (ulong)local_20,uVar12,uVar13);
        local_e = lVar10 + (ulong)local_1f;
        if (local_22 < local_26) {
          local_e = local_e + 0x83d600;
        }
        if (local_e < CONCAT22(local_6,local_8)) {
          FUN_10a8_1cb4(local_8 - (int)local_e);
        }
        bVar9 = 0xfff1 < local_8;
        local_8 = local_8 + 0xe;
        local_6 = local_6 + (uint)bVar9;
        FUN_10a8_1daa(0x60,0x60,iVar4,iVar3,0x50,0x50,8,8,0xffa0,0xffa0,0x5f,0x5f,local_1c,local_1e,
                      iVar2,iVar1,local_a);
        FUN_1010_0a38(&local_22);
        uVar13 = 0;
        uVar12 = 100;
        uVar8 = 0;
        uVar7 = 0x3c;
        lVar10 = FUN_1010_0b0a(local_22,0,0x3c,0);
        lVar10 = FUN_1010_0b0a(lVar10 + (ulong)local_21,uVar7,uVar8);
        lVar10 = FUN_1010_0b0a(lVar10 + (ulong)local_20,uVar12,uVar13);
        local_e = lVar10 + (ulong)local_1f;
        if (local_22 < local_26) {
          local_e = local_e + 0x83d600;
        }
        if (local_e < CONCAT22(local_6,local_8)) {
          FUN_10a8_1cb4(local_8 - (int)local_e);
        }
        bVar9 = 0xfff1 < local_8;
        local_8 = local_8 + 0xe;
        local_6 = local_6 + (uint)bVar9;
        FUN_10a8_1daa(0x60,0x60,iVar4,iVar3,0x60,0x60,0,0,0x60,0x60,0,0,local_1c,local_1e,iVar2,
                      iVar1,local_a);
        FUN_1010_0a38(&local_22);
        uVar13 = 0;
        uVar12 = 100;
        uVar8 = 0;
        uVar7 = 0x3c;
        lVar10 = FUN_1010_0b0a(local_22,0,0x3c,0);
        lVar10 = FUN_1010_0b0a(lVar10 + (ulong)local_21,uVar7,uVar8);
        uVar8 = 0x1010;
        lVar10 = FUN_1010_0b0a(lVar10 + (ulong)local_20,uVar12,uVar13);
        local_e = lVar10 + (ulong)local_1f;
        if (local_22 < local_26) {
          local_e = local_e + 0x83d600;
        }
        if (local_e < CONCAT22(local_6,local_8)) {
          FUN_10a8_1cb4(local_8 - (int)local_e);
        }
        if (local_18 != 0) {
          uVar8 = 0x2cf0;
          SELECTOBJECT(0x1010,local_18);
        }
        goto LAB_10a8_1c15;
      }
      goto LAB_10a8_1c6b;
    }
  }
  if (iVar1 != 0) {
    uVar7 = 0x1058;
    FUN_1058_1f08(iVar1);
  }
LAB_10a8_1c7f:
  uVar8 = DAT_10f8_4eae;
  RELEASEDC(uVar7,local_a);
  if (local_1c != 0) {
    DELETEOBJECT(0x2cf0,local_1c,uVar8);
  }
  if (local_1e != 0) {
    DELETEOBJECT(0x2cf0,local_1e);
  }
  return;
}


