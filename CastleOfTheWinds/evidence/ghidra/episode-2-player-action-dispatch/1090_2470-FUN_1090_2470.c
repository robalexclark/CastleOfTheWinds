// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:2470; signature and types are provisional.
// Calls: [FUN_1088_135c, GDI::SELECTCLIPRGN, GDI::SETPIXEL, FUN_1010_0b0a, FUN_1010_0a38, GDI::CREATEELLIPTICRGN, USER::RELEASEDC, GDI::DELETEOBJECT, USER::GETDC, FUN_1040_031a]
// Callers: [FUN_1068_070a, FUN_1090_13a4]

/* WARNING: Removing unreachable block (ram,0x10902613) */

void __stdcall16far FUN_1090_2470(int param_1,int param_2)

{
  uint uVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  int unaff_BP;
  int iVar5;
  long lVar6;
  undefined4 uVar7;
  undefined2 uVar8;
  undefined2 uVar9;
  undefined2 uVar10;
  undefined2 uVar11;
  byte local_1a;
  byte local_19;
  byte local_18;
  byte local_17;
  byte local_16;
  byte local_15;
  byte local_14;
  byte local_13;
  int local_12;
  int local_10;
  int local_e;
  ulong local_c;
  undefined4 local_8;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar5 = (param_1 - DAT_10d8_3d92) * 0x20;
  local_10 = (param_2 - DAT_10d8_4cee) * 0x20;
  local_8._2_2_ = 100;
  if ((DAT_10d8_00b6 != 0) && (DAT_10d8_4fce == '\x01')) {
    FUN_1010_0a38(&local_16);
    uVar11 = 0;
    uVar10 = 100;
    uVar9 = 0;
    uVar8 = 0x3c;
    lVar6 = FUN_1010_0b0a(local_16,0,0x3c,0);
    uVar7 = FUN_1010_0b0a(lVar6 + (ulong)local_15,uVar8,uVar9);
    uVar1 = (uint)uVar7 + (uint)local_14;
    lVar6 = FUN_1010_0b0a(uVar1 + 1,
                          (int)((ulong)uVar7 >> 0x10) + (uint)CARRY2((uint)uVar7,(uint)local_14) +
                          (uint)(0xfffe < uVar1),uVar10,uVar11);
    local_c = lVar6 + (ulong)local_13;
    local_e = GETDC(0x1010,DAT_10d8_4fc6);
    if (local_e != 0) {
      local_12 = iVar5;
      iVar2 = CREATEELLIPTICRGN(0x32f0,local_10 + 0x20,iVar5 + 0x20,local_10);
      if (iVar2 != 0) {
        iVar3 = local_e;
        SELECTCLIPRGN(0x32f0,iVar2);
        DELETEOBJECT(0x32f0,iVar2,iVar3,iVar5);
      }
      do {
        local_8._2_2_ = 100;
        do {
          iVar2 = FUN_1040_031a(0x20);
          iVar3 = FUN_1040_031a(0x20);
          iVar2 = iVar2 + local_12;
          iVar3 = iVar3 + local_10;
          iVar5 = local_e;
          iVar4 = FUN_1040_031a(8);
          SETPIXEL(0x1090,*(undefined2 *)(iVar4 * 4 + 0x2641),*(undefined2 *)(iVar4 * 4 + 0x2643),
                   iVar3,iVar2);
          local_8._2_2_ = local_8._2_2_ + -1;
        } while (local_8._2_2_ != 0);
        FUN_1010_0a38(&local_1a,iVar5);
        uVar11 = 0;
        uVar10 = 100;
        uVar9 = 0;
        uVar8 = 0x3c;
        lVar6 = FUN_1010_0b0a(local_1a,0,0x3c,0);
        lVar6 = FUN_1010_0b0a(lVar6 + (ulong)local_19,uVar8,uVar9);
        lVar6 = FUN_1010_0b0a(lVar6 + (ulong)local_18,uVar10,uVar11);
        local_8 = lVar6 + (ulong)local_17;
        if (local_1a < local_16) {
          local_8 = local_8 + 0x83d600;
        }
      } while (local_8 < local_c);
      RELEASEDC(0x1010,local_e);
      FUN_1088_135c(0,param_1,param_2);
    }
  }
  return;
}


