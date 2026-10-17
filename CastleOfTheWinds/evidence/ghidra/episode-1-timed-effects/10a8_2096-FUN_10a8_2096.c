// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:2096; signature and types are provisional.
// Calls: [FUN_10a8_1cb4, USER::RELEASEDC, GDI::SETROP2, USER::GETDC, FUN_1010_0a38, GDI::ARC, FUN_1010_0b0a]
// Callers: [FUN_1080_070a, FUN_10a8_0f68, FUN_10a8_1036]

/* WARNING: Removing unreachable block (ram,0x10a8223f) */

void __stdcall16far FUN_10a8_2096(uint param_1,int param_2,int param_3)

{
  uint uVar1;
  int iVar2;
  int unaff_BP;
  int iVar3;
  uint uVar4;
  bool bVar5;
  long lVar6;
  undefined4 uVar7;
  undefined2 uVar8;
  undefined2 uVar9;
  undefined2 uVar10;
  int iVar11;
  undefined2 uVar12;
  byte local_1e;
  byte local_1d;
  byte local_1c;
  byte local_1b;
  byte local_1a;
  byte local_19;
  byte local_18;
  byte local_17;
  undefined2 local_16;
  uint local_14;
  int local_12;
  uint local_10;
  uint local_e;
  int local_c;
  undefined2 local_a;
  undefined4 local_8;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_8._2_2_ = 4;
  uVar4 = (param_1 >> 4) + 4;
  if ((DAT_10f8_00b6 != 0) && (DAT_10f8_4eb6 == '\x01')) {
    FUN_1010_0a38(&local_1a);
    uVar12 = 0;
    uVar10 = 100;
    uVar9 = 0;
    uVar8 = 0x3c;
    lVar6 = FUN_1010_0b0a(local_1a,0,0x3c,0);
    lVar6 = FUN_1010_0b0a(lVar6 + (ulong)local_19,uVar8,uVar9);
    uVar7 = FUN_1010_0b0a(lVar6 + (ulong)local_18,uVar10,uVar12);
    uVar1 = (uint)uVar7 + (uint)local_17;
    local_e = uVar1 + 0xe;
    local_c = (int)((ulong)uVar7 >> 0x10) + (uint)CARRY2((uint)uVar7,(uint)local_17) +
              (uint)(0xfff1 < uVar1);
    iVar2 = GETDC(0x1010,DAT_10f8_4eae);
    if (iVar2 != 0) {
      uVar8 = 0x2cf0;
      iVar11 = iVar2;
      local_16 = SETROP2(0x2cf0,6);
      local_a = 0x10;
      local_10 = 0;
      if (uVar4 != 0) {
        iVar3 = 0x10;
        local_14 = uVar4;
        local_12 = iVar2;
        do {
          uVar9 = uVar8;
          if (local_10 < local_14 - 4) {
            iVar2 = param_3 - iVar3;
            uVar9 = 0x2cf0;
            ARC(uVar8,param_2,iVar2,param_2,iVar2,param_2 + iVar3,param_3 + iVar3,param_2 - iVar3,
                iVar2);
          }
          if (3 < local_10) {
            iVar2 = param_3 - (iVar3 + -0x40);
            ARC(uVar9,param_2,iVar2,param_2,iVar2,iVar3 + -0x40 + param_2,iVar3 + -0x40 + param_3,
                -((iVar3 + -0x40) - param_2),iVar2);
          }
          FUN_1010_0a38(&local_1e,iVar11);
          uVar12 = 0;
          uVar10 = 100;
          uVar9 = 0;
          uVar8 = 0x3c;
          lVar6 = FUN_1010_0b0a(local_1e,0,0x3c,0);
          lVar6 = FUN_1010_0b0a(lVar6 + (ulong)local_1d,uVar8,uVar9);
          uVar8 = 0x1010;
          lVar6 = FUN_1010_0b0a(lVar6 + (ulong)local_1c,uVar10,uVar12);
          local_8 = lVar6 + (ulong)local_1b;
          if (local_1e < local_1a) {
            local_8 = local_8 + 0x83d600;
          }
          if (local_8 < CONCAT22(local_c,local_e)) {
            FUN_10a8_1cb4(local_e - (int)local_8);
          }
          bVar5 = 0xfff1 < local_e;
          local_e = local_e + 0xe;
          local_c = local_c + (uint)bVar5;
          iVar3 = iVar3 + 0x10;
          local_10 = local_10 + 1;
          iVar2 = local_12;
        } while (local_10 < local_14);
      }
      SETROP2(uVar8,local_16);
      RELEASEDC(0x2cf0,iVar2);
    }
  }
  return;
}


