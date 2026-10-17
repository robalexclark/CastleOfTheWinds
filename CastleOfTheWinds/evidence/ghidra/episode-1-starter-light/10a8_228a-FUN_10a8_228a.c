// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:228a; signature and types are provisional.
// Calls: [GDI::DELETEOBJECT, FUN_1058_0314, FUN_1010_0a38, USER::RELEASEDC, GDI::SELECTCLIPRGN, FUN_1010_0b0a, GDI::MOVETO, GDI::LINETO, FUN_10a0_1326, USER::GETDC, GDI::SETROP2, GDI::CREATEELLIPTICRGN]
// Callers: [FUN_10a8_0e90]

/* WARNING: Removing unreachable block (ram,0x10a82438) */

void __stdcall16far FUN_10a8_228a(int param_1,int param_2)

{
  int iVar1;
  uint uVar2;
  int iVar3;
  int iVar4;
  int iVar5;
  int unaff_BP;
  long lVar6;
  undefined4 uVar7;
  int iVar8;
  undefined2 uVar9;
  undefined2 uVar10;
  undefined2 uVar11;
  undefined2 uVar12;
  byte local_1c;
  byte local_1b;
  byte local_1a;
  byte local_19;
  byte local_18;
  byte local_17;
  byte local_16;
  byte local_15;
  undefined2 local_14;
  int local_12;
  int local_10;
  int local_e;
  ulong local_c;
  undefined4 local_8;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_10 = (param_1 - DAT_10f8_3d84) * 0x20;
  local_e = (param_2 - DAT_10f8_4be8) * 0x20;
  local_8._2_2_ = 100;
  if ((DAT_10f8_00b6 != 0) && (DAT_10f8_4eb6 == '\x01')) {
    FUN_1010_0a38(&local_18);
    uVar12 = 0;
    uVar11 = 100;
    uVar10 = 0;
    uVar9 = 0x3c;
    lVar6 = FUN_1010_0b0a(local_18,0,0x3c,0);
    uVar7 = FUN_1010_0b0a(lVar6 + (ulong)local_17,uVar9,uVar10);
    uVar2 = (uint)uVar7 + (uint)local_16;
    lVar6 = FUN_1010_0b0a(uVar2 + 1,
                          (int)((ulong)uVar7 >> 0x10) + (uint)CARRY2((uint)uVar7,(uint)local_16) +
                          (uint)(0xfffe < uVar2),uVar11,uVar12);
    local_c = lVar6 + (ulong)local_15;
    iVar3 = GETDC(0x1010,DAT_10f8_4eae);
    if (iVar3 != 0) {
      iVar5 = iVar3;
      local_14 = SETROP2(0x2cf0,6);
      iVar8 = local_10;
      iVar4 = CREATEELLIPTICRGN(0x2cf0,local_e + 0x20,local_10 + 0x20,local_e);
      local_12 = iVar3;
      iVar1 = local_10;
      if (iVar4 != 0) {
        SELECTCLIPRGN(0x2cf0,iVar4);
        DELETEOBJECT(0x2cf0,iVar4,iVar3,iVar8,iVar5);
        iVar1 = local_10;
      }
      do {
        local_8._2_2_ = 100;
        do {
          iVar5 = FUN_1058_0314(0x20);
          iVar3 = iVar5 + iVar1;
          iVar8 = local_12;
          iVar4 = FUN_1058_0314(0x20);
          iVar4 = iVar4 + local_e;
          MOVETO(0x1058,iVar4,iVar3);
          iVar3 = local_12;
          LINETO(0x2cf0,iVar4,iVar5 + iVar1 + 1);
          local_8._2_2_ = local_8._2_2_ + -1;
        } while (local_8._2_2_ != 0);
        FUN_1010_0a38(&local_1c,iVar3,iVar8);
        uVar12 = 0;
        uVar11 = 100;
        uVar10 = 0;
        uVar9 = 0x3c;
        lVar6 = FUN_1010_0b0a(local_1c,0,0x3c,0);
        lVar6 = FUN_1010_0b0a(lVar6 + (ulong)local_1b,uVar9,uVar10);
        lVar6 = FUN_1010_0b0a(lVar6 + (ulong)local_1a,uVar11,uVar12);
        iVar3 = local_12;
        local_8 = lVar6 + (ulong)local_19;
        if (local_1c < local_18) {
          local_8 = local_8 + 0x83d600;
        }
      } while (local_8 < local_c);
      SETROP2(0x1010,local_14);
      RELEASEDC(0x2cf0,iVar3);
      FUN_10a0_1326(0,param_1,param_2);
    }
  }
  return;
}


