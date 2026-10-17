// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1008:1b94; signature and types are provisional.
// Calls: [USER::GETCLIENTRECT, USER::BEGINPAINT, GDI::SETBKMODE, GDI::DELETEOBJECT, FUN_1040_1a64, GDI::TEXTOUT, FUN_1010_0a00, FUN_1088_0e74, USER::LOADBITMAP, USER::ENDPAINT, GDI::GETOBJECT, FUN_1010_07e6, GDI::SELECTOBJECT, GDI::GETTEXTEXTENT, USER::FILLRECT]
// Callers: [DUNGEONWNDPROC]

void __cdecl16far FUN_1008_1b94(void)

{
  char *pcVar1;
  int iVar2;
  int iVar3;
  uint uVar4;
  uint uVar5;
  int unaff_BP;
  char *pcVar6;
  undefined2 unaff_CS;
  undefined2 uVar7;
  undefined2 unaff_SS;
  undefined4 uVar8;
  int iVar9;
  int iVar10;
  char local_14c [256];
  undefined1 local_4c [4];
  undefined1 local_48 [28];
  undefined1 local_2c [2];
  int local_2a;
  undefined1 local_1e [4];
  int local_1a;
  undefined1 local_16;
  undefined1 local_15;
  undefined2 local_14;
  int local_10;
  int local_e;
  int local_c;
  int local_a;
  undefined4 local_8;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  GETCLIENTRECT(unaff_CS,local_1e,unaff_SS);
  iVar2 = BEGINPAINT(0x32f0,local_4c,unaff_SS,DAT_10d8_4fc6);
  if (iVar2 != 0) {
    iVar9 = iVar2;
    FILLRECT(0x32f0,DAT_10d8_3cf2,local_48,unaff_SS);
    uVar7 = DAT_10d8_3d38;
    iVar3 = LOADBITMAP(0x32f0,0xe,0);
    if (iVar3 != 0) {
      iVar10 = iVar3;
      GETOBJECT(0x32f0,local_2c,unaff_SS,0xe);
      local_c = 0;
      FUN_1088_0e74(iVar3,0,local_1a - local_2a >> 1,iVar2);
      DELETEOBJECT(0x1088,iVar3,iVar10,uVar7,iVar9);
    }
    uVar7 = 0x1040;
    local_a = FUN_1040_1a64(0,1,0xffe8);
    if (local_a == 0) {
      local_e = 0;
    }
    else {
      uVar7 = 0x32f0;
      local_e = SELECTOBJECT(0x1040,local_a);
    }
    iVar9 = iVar2;
    SETBKMODE(uVar7,1);
    pcVar6 = (char *)&DAT_10d8_41a0;
    uVar4 = 0xffff;
    do {
      if (uVar4 == 0) break;
      uVar4 = uVar4 - 1;
      pcVar1 = pcVar6;
      pcVar6 = pcVar6 + 1;
    } while (*pcVar1 != '\0');
    local_10 = ~uVar4 - 1;
    iVar10 = iVar2;
    local_8 = GETTEXTEXTENT(0x32f0,local_10,(undefined1 *)&DAT_10d8_41a0,0x10d8);
    uVar4 = DAT_10d8_4234 - 0x32;
    iVar3 = iVar2;
    TEXTOUT(0x32f0,local_10,(undefined1 *)&DAT_10d8_41a0,0x10d8,
            ((local_c + 300U) - uVar4 & -(uint)(local_c + 300U < uVar4)) + uVar4,
            (uint)(local_1a - (int)local_8) >> 1);
    FUN_1010_0a00(&local_16,iVar3,iVar10,iVar9);
    FUN_1010_07e6(local_14c,0x17b,local_15,local_16,local_14);
    pcVar6 = local_14c;
    uVar4 = 0xffff;
    do {
      if (uVar4 == 0) break;
      uVar4 = uVar4 - 1;
      pcVar1 = pcVar6;
      pcVar6 = pcVar6 + 1;
    } while (*pcVar1 != '\0');
    iVar9 = iVar2;
    uVar8 = GETTEXTEXTENT(0x1010,~uVar4 - 1,local_14c,unaff_SS);
    uVar5 = DAT_10d8_4234 - 0x1e;
    local_8 = uVar8;
    TEXTOUT(0x32f0,~uVar4 - 1,local_14c,unaff_SS,
            ((local_c + 0x140U) - uVar5 & -(uint)(local_c + 0x140U < uVar5)) + uVar5,
            (uint)(local_1a - (int)uVar8) >> 1);
    if (local_e != 0) {
      SELECTOBJECT(0x32f0,local_e);
    }
    if (local_a != 0) {
      DELETEOBJECT(0x32f0,local_a,iVar2,iVar9);
    }
    ENDPAINT(0x32f0,local_4c,unaff_SS);
  }
  return;
}


