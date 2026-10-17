// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1008:18b8; signature and types are provisional.
// Calls: [FUN_1010_07e6, USER::GETCLIENTRECT, FUN_1060_0000, GDI::DELETEOBJECT, USER::LOADBITMAP, USER::DRAWTEXT, GDI::GETOBJECT, FUN_10a0_0e3e, USER::ENDPAINT, GDI::SETBKMODE, USER::SETRECT, GDI::SELECTOBJECT, USER::BEGINPAINT, USER::FILLRECT, FUN_1010_0a00, FUN_1058_1a66]
// Callers: [DUNGEONWNDPROC]

/* WARNING: Globals starting with '_' overlap smaller symbols at the same address */

void __cdecl16far FUN_1008_18b8(void)

{
  char *pcVar1;
  int iVar2;
  int iVar3;
  uint uVar4;
  int unaff_BP;
  char *pcVar5;
  undefined2 unaff_CS;
  undefined2 uVar6;
  undefined2 unaff_SS;
  int iVar7;
  int iVar8;
  char local_14a [256];
  undefined1 local_4a [4];
  undefined1 local_46 [28];
  undefined1 local_2a [2];
  int local_28;
  int local_26;
  undefined1 local_1c [2];
  int local_1a;
  int local_18;
  int local_16;
  undefined1 local_14;
  undefined1 local_13;
  undefined2 local_12;
  int local_e;
  int local_c;
  int local_a;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  GETCLIENTRECT(unaff_CS,local_1c,unaff_SS);
  iVar2 = BEGINPAINT(0x2cf0,local_4a,unaff_SS,DAT_10f8_4eae);
  if (iVar2 != 0) {
    local_6 = iVar2;
    FILLRECT(0x2cf0,DAT_10f8_3ce2,local_46,unaff_SS);
    uVar6 = DAT_10f8_3d28;
    iVar3 = LOADBITMAP(0x2cf0,0xc,0);
    if (iVar3 != 0) {
      iVar7 = iVar3;
      GETOBJECT(0x2cf0,local_2a,unaff_SS,0xe);
      local_c = local_16 - local_26 >> 2;
      local_8 = local_18 - local_28 >> 1;
      FUN_10a0_0e3e(iVar3,local_c,local_8,local_6);
      DELETEOBJECT(0x10a0,iVar3,iVar7,uVar6,iVar2);
    }
    uVar6 = 0x1058;
    local_a = FUN_1058_1a66(0,1,0xffe8);
    local_e = 0;
    if (local_a != 0) {
      uVar6 = 0x2cf0;
      local_e = SELECTOBJECT(0x1058,local_a);
    }
    SETBKMODE(uVar6,1);
    iVar2 = local_8 + 0xfa;
    SETRECT(0x2cf0,0,iVar2,local_c + 0x5a,local_8 + 100,local_1c);
    if (DAT_10f8_40ae == '\0') {
      DAT_10f8_40ae = s_John_Doe_10f8_0169[0];
      DAT_10f8_40af = s_John_Doe_10f8_0169[1];
      DAT_10f8_40b0._0_1_ = s_John_Doe_10f8_0169[2];
      DAT_10f8_40b0._1_1_ = s_John_Doe_10f8_0169[3];
      DAT_10f8_40b2._0_1_ = s_John_Doe_10f8_0169[4];
      DAT_10f8_40b2._1_1_ = s_John_Doe_10f8_0169[5];
      DAT_10f8_40b4._0_1_ = s_John_Doe_10f8_0169[6];
      DAT_10f8_40b4._1_1_ = s_John_Doe_10f8_0169[7];
      DAT_10f8_40b6 = s_John_Doe_10f8_0169[8];
    }
    pcVar5 = (char *)&DAT_10f8_40ae;
    uVar4 = 0xffff;
    do {
      if (uVar4 == 0) break;
      uVar4 = uVar4 - 1;
      pcVar1 = pcVar5;
      pcVar5 = pcVar5 + 1;
    } while (*pcVar1 != '\0');
    local_c = ~uVar4 - 1;
    DRAWTEXT(0x2cf0,0x411,local_1c,unaff_SS,local_c,(undefined1 *)&DAT_10f8_40ae,0x10f8);
    iVar8 = local_6;
    local_18 = iVar2;
    DRAWTEXT(0x2cf0,0x11,local_1c,unaff_SS,local_c,(undefined1 *)&DAT_10f8_40ae,0x10f8);
    local_1a = local_16;
    local_16 = 0;
    pcVar5 = local_14a;
    uVar6 = unaff_SS;
    iVar7 = local_6;
    local_18 = iVar2;
    local_c = FUN_1060_0000(local_14a,0x226);
    local_c = local_c + -1;
    DRAWTEXT(0x1060,0x411,local_1c,unaff_SS,local_c,pcVar5,uVar6);
    iVar3 = local_6;
    local_18 = iVar2;
    DRAWTEXT(0x2cf0,0x11,local_1c,unaff_SS,local_c,local_14a,unaff_SS);
    local_1a = local_16;
    local_16 = 0;
    local_18 = iVar2;
    FUN_1010_0a00(&local_14,iVar3,iVar7,iVar8);
    FUN_1010_07e6(local_14a,0x172,local_13,local_14,local_12);
    pcVar5 = local_14a;
    uVar4 = 0xffff;
    do {
      if (uVar4 == 0) break;
      uVar4 = uVar4 - 1;
      pcVar1 = pcVar5;
      pcVar5 = pcVar5 + 1;
    } while (*pcVar1 != '\0');
    DRAWTEXT(0x1010,0x411,local_1c,unaff_SS,~uVar4 - 1,local_14a,unaff_SS);
    local_18 = iVar2;
    DRAWTEXT(0x2cf0,0x11,local_1c,unaff_SS,~uVar4 - 1,local_14a,unaff_SS);
    local_1a = local_16;
    local_16 = 0;
    uVar6 = 0x1058;
    local_18 = iVar2;
    iVar3 = FUN_1058_1a66(0,1,0xffee);
    if (iVar3 != 0) {
      uVar6 = 0x2cf0;
      SELECTOBJECT(0x1058,iVar3);
    }
    pcVar5 = (char *)&DAT_10f8_4d8e;
    uVar4 = 0xffff;
    do {
      if (uVar4 == 0) break;
      uVar4 = uVar4 - 1;
      pcVar1 = pcVar5;
      pcVar5 = pcVar5 + 1;
    } while (*pcVar1 != '\0');
    iVar8 = local_6;
    DRAWTEXT(uVar6,0x411,local_1c,unaff_SS,~uVar4 - 1,(undefined2 *)&DAT_10f8_4d8e,0x10f8);
    iVar7 = local_6;
    local_18 = iVar2;
    DRAWTEXT(0x2cf0,0x11,local_1c,unaff_SS,~uVar4 - 1,(undefined2 *)&DAT_10f8_4d8e,0x10f8);
    if (local_e != 0) {
      SELECTOBJECT(0x2cf0,local_e);
    }
    if (local_a != 0) {
      DELETEOBJECT(0x2cf0,local_a,iVar7,iVar8);
    }
    if (iVar3 != 0) {
      DELETEOBJECT(0x2cf0,iVar3,iVar7,iVar8);
    }
    ENDPAINT(0x2cf0,local_4a,unaff_SS);
  }
  return;
}


