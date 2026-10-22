// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1008:0af0; signature and types are provisional.
// Calls: [USER::DESTROYMENU, GDI::DELETEMETAFILE, GDI::DELETEDC, USER::GETMENU, GDI::DELETEOBJECT]
// Callers: [FUN_1000_0000, WNDPROC]

void __cdecl16far FUN_1008_0af0(void)

{
  int *piVar1;
  undefined2 unaff_CS;
  undefined2 uVar2;
  undefined2 uVar3;
  int local_8;
  
  local_8 = 0;
  piVar1 = (int *)&DAT_10f8_3d02;
  do {
    uVar2 = unaff_CS;
    if (*piVar1 != 0) {
      uVar2 = 0x2cf0;
      DELETEOBJECT(unaff_CS,*piVar1);
    }
    piVar1 = piVar1 + 1;
    unaff_CS = uVar2;
  } while (piVar1 < (int *)&DAT_10f8_3d12);
  piVar1 = (int *)&DAT_10f8_4e2a;
  do {
    uVar3 = uVar2;
    if (*piVar1 != 0) {
      uVar3 = 0x2cf0;
      DELETEOBJECT(uVar2,*piVar1);
    }
    piVar1 = piVar1 + 1;
    uVar2 = uVar3;
  } while (piVar1 < (int *)&DAT_10f8_4e42);
  DELETEOBJECT(uVar3,DAT_10f8_4e44);
  if (DAT_10f8_3ce2 != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_3ce2);
  }
  if (DAT_10f8_3ce8 != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_3ce8);
  }
  if (DAT_10f8_3ce4 != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_3ce4);
  }
  if (DAT_10f8_3ce6 != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_3ce6);
  }
  if (DAT_10f8_3cf0 != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_3cf0);
  }
  if (DAT_10f8_3cea != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_3cea);
  }
  if (DAT_10f8_3cec != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_3cec);
  }
  if (DAT_10f8_3cee != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_3cee);
  }
  if (DAT_10f8_3cf2 != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_3cf2);
  }
  if (DAT_10f8_3cf4 != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_3cf4);
  }
  if (DAT_10f8_41de != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_41de);
  }
  if (DAT_10f8_4eaa != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_4eaa);
  }
  if (DAT_10f8_495c != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_495c);
  }
  if (DAT_10f8_3cf8 != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_3cf8);
  }
  if (DAT_10f8_4ea2 != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_4ea2);
  }
  if (DAT_10f8_4ea0 != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_4ea0);
  }
  if (DAT_10f8_4c6c != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_4c6c);
  }
  if (DAT_10f8_4916 != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_4916);
  }
  if (DAT_10f8_3d82 != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_3d82);
  }
  piVar1 = (int *)&DAT_10f8_4c70;
  do {
    if (*piVar1 != 0) {
      DELETEOBJECT(0x2cf0,*piVar1);
    }
    piVar1 = piVar1 + 1;
  } while (piVar1 < (int *)&DAT_10f8_4cba);
  if (DAT_10f8_413c != 0) {
    DELETEDC(0x2cf0,DAT_10f8_413c);
  }
  if (DAT_10f8_413e != 0) {
    DELETEDC(0x2cf0,DAT_10f8_413e);
  }
  if (DAT_10f8_4144 != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_4144);
  }
  if (DAT_10f8_4146 != 0) {
    DELETEOBJECT(0x2cf0,DAT_10f8_4146);
  }
  if (DAT_10f8_4cc0 != 0) {
    local_8 = GETMENU(0x2cf0,DAT_10f8_4cc0);
  }
  if ((DAT_10f8_4eb0 != 0) && (DAT_10f8_4eb0 != local_8)) {
    DESTROYMENU(0x2cf0,DAT_10f8_4eb0);
  }
  if ((DAT_10f8_4d8a != 0) && (DAT_10f8_4d8a != local_8)) {
    DESTROYMENU(0x2cf0,DAT_10f8_4d8a);
  }
  if ((DAT_10f8_3d26 != 0) && (local_8 != DAT_10f8_3d26)) {
    DESTROYMENU(0x2cf0,DAT_10f8_3d26);
  }
  if (DAT_10f8_4dec != 0) {
    DELETEMETAFILE(0x2cf0,DAT_10f8_4dec);
  }
  if (DAT_10f8_4e46 != 0) {
    DELETEMETAFILE(0x2cf0,DAT_10f8_4e46);
  }
  return;
}


